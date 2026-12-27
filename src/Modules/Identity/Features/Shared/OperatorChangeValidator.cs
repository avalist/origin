using FluentValidation;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Features.Shared;

/// <summary>What every change to an operator carries.</summary>
internal interface IOperatorChange
{
    string Email { get; }
    string PerformedBy { get; }
    string Reason { get; }
}

internal abstract class OperatorChangeValidator<TCommand> : AbstractValidator<TCommand>
    where TCommand : IOperatorChange
{
    protected OperatorChangeValidator()
    {
        var email = OperatorError.InvalidEmail();
        RuleFor(command => command.Email).Must(value => value.Trim().Length is > 0 and <= 254)
            .WithErrorCode(email.Code).WithMessage(email.Message);
        RuleFor(command => command.PerformedBy).Must(value => value.Trim().Length is > 0 and <= 128)
            .WithErrorCode("operator.invalid_name").WithMessage("Give your name, at most 128 characters.");
        RuleFor(command => command.Reason).Must(value => value.Trim().Length is >= 10 and <= 300)
            .WithErrorCode("operator.invalid_reason").WithMessage("Give a reason of 10 to 300 characters.");
    }
}
