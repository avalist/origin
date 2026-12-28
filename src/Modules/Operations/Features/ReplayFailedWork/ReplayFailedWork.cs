using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Operations.Features.Shared;

namespace Origin.Modules.Operations.Features.ReplayFailedWork;

internal sealed record ReplayFailedWorkCommand(string Reason) : ICommand<Result>
{
    [JsonIgnore]
    public string Module { get; init; } = "";

    [JsonIgnore]
    public Guid Id { get; init; }
}

internal sealed class ReplayFailedWorkValidator : AbstractValidator<ReplayFailedWorkCommand>
{
    public ReplayFailedWorkValidator() => RuleFor(command => command.Reason).IsReason();
}

internal sealed class ReplayFailedWorkCommandHandler(IOutboxAdministration outbox, IActorContext actor)
    : ICommandHandler<ReplayFailedWorkCommand, Result>
{
    public Task<Result> Handle(ReplayFailedWorkCommand request, CancellationToken cancellationToken) =>
        outbox.ReplayAsync(request.Module, request.Id, actor.AccountId!.Value, request.Reason.Trim(), cancellationToken);
}

internal sealed class ReplayFailedWorkEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/admin/failed-work/{module}/{id:guid}/replay",
                async (string module, Guid id, ReplayFailedWorkCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Module = module, Id = id }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.WorkReplay)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("ReplayFailedWork")
            .WithTags("Admin");
}
