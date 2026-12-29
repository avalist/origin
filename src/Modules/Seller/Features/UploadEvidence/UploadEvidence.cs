using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.DeleteEvidence;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.UploadEvidence;

/// <summary><c>ReadAsync</c> reads the request body, which happens only once the upload is allowed.</summary>
internal sealed record UploadEvidenceCommand(string Type, Func<CancellationToken, Task<Result<PrivateFile>>> ReadAsync)
    : ICommand<Result<UploadedFile>>;

internal sealed record UploadedFile(Guid Id);

internal sealed class UploadEvidenceValidator : AbstractValidator<UploadEvidenceCommand>
{
    public UploadEvidenceValidator() =>
        RuleFor(command => command.Type).Must(value => DocumentTypes.All.Contains(value, StringComparer.Ordinal))
            .WithErrorCode("type_invalid")
            .WithMessage("Choose one of: identity, premises, food_permit, content_rights.");
}

internal sealed class UploadEvidenceCommandHandler(
    SellerDbContext context, IPrivateFileStore files, IActivityGate activities, IBrandContext caller,
    IActorContext actor, IHostEnvironment environment, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<UploadEvidenceCommand, Result<UploadedFile>>
{
    public async Task<Result<UploadedFile>> Handle(UploadEvidenceCommand request, CancellationToken cancellationToken)
    {
        // There is no malware scanner to configure yet, so nothing else can allow uploads.
        if (!environment.IsDevelopment())
            return EvidenceError.UploadsDisabled();

        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];
        var draft = await context.FindDraftAsync(caller.BrandId, cancellationToken);
        if (draft.IsFailure)
            return draft.Errors[0];

        var read = await request.ReadAsync(cancellationToken);
        if (!read.TryGetValue(out var content))
            return read.Errors[0];

        using var deadline = new CancellationTokenSource(Timeout.InfiniteTimeSpan, time);
        var added = await AddAsync(request.Type, content, deadline, cancellationToken);
        if (!added.TryGetValue(out var file))
            return added.Errors[0];

        // From here the caller's own token is not used. Finishing is better than an upload that is left unfinished.
        var stored = await StoreAsync(file, content, deadline.Token);
        return await FinishAsync(file.Id, stored);
    }

    /// <summary>Saves the row before the object exists, so that an upload which is cut off stays visible.</summary>
    private async Task<Result<EvidenceFile>> AddAsync(
        string type, PrivateFile content, CancellationTokenSource deadline, CancellationToken cancellationToken)
    {
        // Reading a large file takes time, so what was checked before may no longer be true.
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        context.ChangeTracker.Clear();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await context.LockDraftAsync(caller, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        if (await context.SubmissionDocuments.CountAsync(
                row => row.BrandId == caller.BrandId && row.SubmissionId == draft.Id, cancellationToken)
            >= VerificationLimits.Files)
            return EvidenceError.Limit();

        var file = EvidenceFile.Uploading(
            caller.BrandId, actor.AccountId!.Value, content.ContentType, content.Content.Span, time.GetUtcNow());
        deadline.CancelAfter(EvidenceFile.UploadTime);
        context.Add(file);
        context.Add(new SubmissionDocument
        {
            BrandId = caller.BrandId, SubmissionId = draft.Id, FileId = file.Id, Type = type
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return file;
    }

    private async Task<Result> StoreAsync(EvidenceFile file, PrivateFile content, CancellationToken deadline)
    {
        try
        {
            return await files.PutAsync(file.ObjectKey, content, deadline);
        }
        catch (Exception) when (deadline.IsCancellationRequested)
        {
            return FileErrors.Unavailable;
        }
    }

    private async Task<Result<UploadedFile>> FinishAsync(Guid fileId, Result stored)
    {
        context.ChangeTracker.Clear();
        await using var transaction = await context.Database.BeginTransactionAsync(CancellationToken.None);
        await context.LockBrandAsync(caller.BrandId, CancellationToken.None);
        var file = await context.EvidenceFiles.SingleAsync(
            row => row.BrandId == caller.BrandId && row.Id == fileId, CancellationToken.None);

        Result<UploadedFile> result = new UploadedFile(file.Id);
        if (file.State == EvidenceFileState.Removed)
        {
            // The first deletion may have come before the object. A failed attempt can have stored it too.
            context.AppendEvent(new EvidenceRemoved(file.Id), recovery, time);
            result = EvidenceError.Unknown();
        }
        else if (stored.IsSuccess)
        {
            file.FinishUpload(time.GetUtcNow());
        }
        else
        {
            result = stored.Errors[0];
        }

        await context.SaveChangesAsync(CancellationToken.None);
        await transaction.CommitAsync(CancellationToken.None);
        return result;
    }
}

internal sealed class UploadEvidenceEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{VerificationChanges.DraftPath}/files",
                async (string type, HttpRequest request, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new UploadEvidenceCommand(type, request.ReadPrivateFileAsync), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .RequireBrandOwner()
            .AcceptsPrivateFile()
            .Produces<UploadedFile>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict, StatusCodes.Status413PayloadTooLarge,
                StatusCodes.Status503ServiceUnavailable)
            .WithName("UploadEvidence")
            .WithTags("Brand");
}
