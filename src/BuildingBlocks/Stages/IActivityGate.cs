using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Stages;

/// <summary>Says whether a real activity may happen now. The Operations module implements it.</summary>
public interface IActivityGate
{
    /// <summary>
    /// Reads the current state every time, so call it just before the effect and do not keep the answer. A failed
    /// read denies. The failure never says why, because the reason is for operators only.
    /// </summary>
    /// <param name="activity">The activity about to happen.</param>
    /// <param name="brandId">The brand it is for. Only an activity with a brand scope takes one.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    Task<Result> CheckAsync(Activity activity, Guid? brandId, CancellationToken cancellationToken);

    /// <summary>
    /// The brands among <paramref name="brandIds"/> for which <see cref="CheckAsync"/> would succeed, with one read for
    /// a list of many brands. A failed read allows none. Keep the answer no longer than the request.
    /// </summary>
    /// <param name="activity">An activity with a brand scope.</param>
    /// <param name="brandIds">The brands to ask for.</param>
    /// <param name="cancellationToken">Stops the read.</param>
    Task<IReadOnlySet<Guid>> FindAllowedAsync(
        Activity activity, IReadOnlyCollection<Guid> brandIds, CancellationToken cancellationToken);
}

public static class ActivityError
{
    public static Error Unavailable() => Error.Forbidden("activity_unavailable", "This is not available right now");
}
