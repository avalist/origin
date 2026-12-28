using FluentValidation;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Domain;

namespace Origin.Modules.Operations.Features.Shared;

/// <summary>A request about one activity, or about one brand within it.</summary>
internal interface IStageRequest
{
    string Activity { get; }
    Guid? BrandId { get; }
}

internal interface IFounderAuthorized
{
    string FounderName { get; }
    DateOnly AuthorizedOn { get; }
    string EvidenceReference { get; }
}

internal static class StageValidation
{
    /// <summary>An unknown activity passes here, because the handler reports it as not found.</summary>
    public static void CheckScope<T>(this AbstractValidator<T> validator) where T : IStageRequest =>
        validator.RuleFor(request => request.BrandId)
            .Must((request, brandId) => brandId is null
                || (brandId != Guid.Empty && Activity.Find(request.Activity) is not { HasBrandScope: false }))
            .WithErrorCode("brand_not_allowed").WithMessage("This activity cannot be set for one brand.");

    public static void CheckAuthorization<T>(this AbstractValidator<T> validator, TimeProvider time)
        where T : IFounderAuthorized
    {
        validator.RuleFor(request => request.FounderName).Must(value => IsText(value, 1, StageLimits.FounderName))
            .WithErrorCode("founder_name_required").WithMessage("Give the founder's name, at most 128 characters.");
        validator.RuleFor(request => request.AuthorizedOn)
            .Must(value => value != default && value <= StageDecision.Today(time.GetUtcNow()))
            .WithErrorCode("authorized_on_invalid").WithMessage("Give the date of the authorization, today or earlier.");
        validator.RuleFor(request => request.EvidenceReference)
            .Must(value => IsText(value, 1, StageLimits.EvidenceReference))
            .WithErrorCode("evidence_required").WithMessage("Say where the evidence is, in at most 300 characters.");
    }

    public static IRuleBuilderOptions<T, string> IsReason<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(value => IsText(value, 10, StageLimits.Reason))
            .WithErrorCode("reason_invalid").WithMessage("Give a reason of 10 to 300 characters.");

    /// <summary>PostgreSQL cannot store a null character.</summary>
    public static bool IsText(string? value, int minimum, int maximum) =>
        value is not null && !value.Contains('\0', StringComparison.Ordinal)
        && value.Trim().Length >= minimum && value.Trim().Length <= maximum;
}
