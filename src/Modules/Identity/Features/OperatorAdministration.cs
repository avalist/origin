using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Features.AddOperator;
using Origin.Modules.Identity.Features.ResetOperator;
using Origin.Modules.Identity.Features.RevokeOperator;

namespace Origin.Modules.Identity.Features;

/// <summary>
/// The contract the server command uses, because a module exposes only its <c>IModule</c> class. It only sends
/// each call to the matching command.
/// </summary>
internal sealed class OperatorAdministration(ISender sender) : IOperatorAdministration
{
    public Task<Result<SetupCodeIssued>> AddAsync(OperatorCommand command, CancellationToken cancellationToken) =>
        sender.Send(new AddOperatorCommand(command.Email, command.PerformedBy, command.Reason), cancellationToken);

    public Task<Result<SetupCodeIssued>> ResetAsync(OperatorCommand command, CancellationToken cancellationToken) =>
        sender.Send(new ResetOperatorCommand(command.Email, command.PerformedBy, command.Reason), cancellationToken);

    public Task<Result> RevokeAsync(OperatorCommand command, CancellationToken cancellationToken) =>
        sender.Send(new RevokeOperatorCommand(command.Email, command.PerformedBy, command.Reason), cancellationToken);
}
