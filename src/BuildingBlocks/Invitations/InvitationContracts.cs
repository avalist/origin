using Origin.BuildingBlocks.Outbox;

namespace Origin.BuildingBlocks.Invitations;

/// <summary>
/// An invitation got a new link to send. It holds only the invitation ID and, as the version, the issue number.
/// </summary>
public sealed record InvitationIssued(Guid AggregateId, int AggregateVersion) : IIntegrationEvent
{
    public static string EventType => "seller.invitation_issued.v1";
}

public enum InvitationMailState
{
    Ready,

    /// <summary>Replaced by a later issue, accepted or withdrawn, so nothing is sent.</summary>
    Ended,

    Expired,

    /// <summary>Brand onboarding is not allowed now. It can be allowed later.</summary>
    ActivityDenied,

    /// <summary>The address of the brand portal is not set.</summary>
    OriginMissing
}

/// <summary>A class and not a record, because the generated text of a record would put the address and link into logs.</summary>
public sealed class InvitationMail
{
    public required string Address { get; init; }
    public required string BrandName { get; init; }

    /// <summary><c>owner</c> or <c>staff</c>.</summary>
    public required string Role { get; init; }

    public required string Link { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
}

/// <param name="State">Whether the email can be sent.</param>
/// <param name="Mail">Set only when <paramref name="State"/> is <see cref="InvitationMailState.Ready"/>.</param>
public sealed record InvitationMailLookup(InvitationMailState State, InvitationMail? Mail = null);

/// <summary>Gives what an invitation email needs. The Seller module implements it.</summary>
public interface IInvitationMail
{
    /// <summary>Ask just before sending, and do not store or log the answer.</summary>
    Task<InvitationMailLookup> FindAsync(Guid invitationId, int issueNumber, CancellationToken cancellationToken);
}

/// <summary>Says how far invitation emails have got. The Notification module implements it.</summary>
public interface IInvitationEmailStatus
{
    /// <summary>
    /// <c>waiting</c>, <c>accepted_by_server</c>, <c>retrying</c>, <c>failed</c> or <c>off</c>, by invitation and
    /// issue number. An issue that the worker has not reached yet is not in the answer.
    /// </summary>
    Task<IReadOnlyDictionary<(Guid InvitationId, int IssueNumber), string>> FindAsync(
        IReadOnlyCollection<Guid> invitationIds, CancellationToken cancellationToken);
}
