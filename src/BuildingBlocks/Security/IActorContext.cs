namespace Origin.BuildingBlocks.Security;

/// <summary>Who is making the current request. Both are null for an anonymous request.</summary>
public interface IActorContext
{
    Guid? AccountId { get; }

    Guid? SessionId { get; }
}
