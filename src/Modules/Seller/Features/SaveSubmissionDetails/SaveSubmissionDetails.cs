using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.SaveSubmissionDetails;

/// <summary><c>Version</c> is the one the owner saw.</summary>
internal sealed record SaveSubmissionDetailsCommand(int Version, SubmissionDetails Details) : ICommand<Result>;

/// <summary>Checks what was filled in. Whether anything is missing matters only when the owner submits.</summary>
internal sealed class SaveSubmissionDetailsValidator : AbstractValidator<SaveSubmissionDetailsCommand>
{
    public SaveSubmissionDetailsValidator() =>
        RuleFor(command => command.Details).Cascade(CascadeMode.Stop)
            .NotNull().WithErrorCode("details_required").WithMessage("Give the details.")
            .SetValidator(new DetailsValidator());

    private sealed class DetailsValidator : AbstractValidator<SubmissionDetails>
    {
        public DetailsValidator()
        {
            RuleFor(details => details.SellerType).Must(value => IsEmpty(value) || SellerTypes.All.Contains(value))
                .WithErrorCode("seller_type_invalid").WithMessage("Choose person or company.");
            // The number of a person would be their national ID, which is never stored.
            RuleFor(details => details.RegistrationNumber)
                .Must((details, value) => IsEmpty(value)
                    || (details.SellerType == SellerTypes.Company && IsDigits(value, VerificationLimits.RegistrationNumber)))
                .WithErrorCode("registration_number_invalid")
                .WithMessage("Give the 13 digits of the company registration, and nothing for a person.");
            RuleFor(details => details.Categories).Must(values => AreSomeOf(BrandCategories.All, values))
                .WithErrorCode("categories_invalid").WithMessage("Choose from: coffee, tea, matcha, craft_chocolate.");
            RuleFor(details => details.Roles).Must(values => AreSomeOf(SellerRoles.All, values))
                .WithErrorCode("roles_invalid").WithMessage("Choose from: maker, importer, reseller.");
            RuleFor(details => details.PostalCode)
                .Must(value => IsEmpty(value) || IsDigits(value, VerificationLimits.PostalCode))
                .WithErrorCode("postal_code_invalid").WithMessage("Give the 5 digits of the postal code.");

            Line(RuleFor(details => details.LegalName), VerificationLimits.Name);
            Line(RuleFor(details => details.AddressLine), VerificationLimits.AddressLine);
            Line(RuleFor(details => details.Subdistrict), VerificationLimits.Area);
            Line(RuleFor(details => details.District), VerificationLimits.Area);
            Line(RuleFor(details => details.Province), VerificationLimits.Area);
            Line(RuleFor(details => details.ContactName), VerificationLimits.Name);
            Line(RuleFor(details => details.PublicName), VerificationLimits.Name);
            Phone(RuleFor(details => details.ContactPhone));
            Phone(RuleFor(details => details.PublicPhone));
            RuleFor(details => details.ContactEmail!).InvitedAddress().When(details => !IsEmpty(details.ContactEmail));
            RuleFor(details => details.PublicEmail!).InvitedAddress().When(details => !IsEmpty(details.PublicEmail));
        }

        private static void Line(IRuleBuilder<SubmissionDetails, string?> rule, int length) =>
            rule.Must(value => IsEmpty(value) || (value!.Trim().Length <= length && !value.Any(char.IsControl)))
                .WithErrorCode("text_invalid").WithMessage($"Give at most {length} characters on one line.");

        private static void Phone(IRuleBuilder<SubmissionDetails, string?> rule) =>
            rule.Must(value => IsEmpty(value) || (value!.Trim().Length <= VerificationLimits.Phone
                    && value.Count(char.IsAsciiDigit) >= 8
                    && value.All(character => char.IsAsciiDigit(character) || "+-() ".Contains(character))))
                .WithErrorCode("phone_invalid").WithMessage("Give a phone number with at least 8 digits.");

        private static bool IsEmpty(string? value) => string.IsNullOrWhiteSpace(value);

        private static bool IsDigits(string? value, int length) =>
            value!.Trim() is var digits && digits.Length == length && digits.All(char.IsAsciiDigit);

        private static bool AreSomeOf(IReadOnlyList<string> known, IReadOnlyList<string>? values) =>
            values is not null && values.All(value => known.Contains(value, StringComparer.Ordinal))
                && values.Distinct(StringComparer.Ordinal).Count() == values.Count;
    }
}

internal sealed class SaveSubmissionDetailsCommandHandler(
    SellerDbContext context, IActivityGate activities, IBrandContext caller)
    : ICommandHandler<SaveSubmissionDetailsCommand, Result>
{
    public async Task<Result> Handle(SaveSubmissionDetailsCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await context.LockDraftAsync(caller, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        if (draft.Version != request.Version)
            return SubmissionError.Changed();

        draft.Change(request.Details);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class SaveSubmissionDetailsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut(VerificationChanges.DraftPath,
                async (SaveSubmissionDetailsCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status409Conflict)
            .WithName("SaveSubmissionDetails")
            .WithTags("Brand");
}
