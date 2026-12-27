namespace Origin.BuildingBlocks.Results;

/// <summary>
/// Lets pipeline behaviors short-circuit with a failure without reflection. Any response type that
/// implements this (<see cref="Result"/> and <see cref="Result{TValue}"/> do) gets validation for free.
/// </summary>
public interface IFailureFactory<TSelf> where TSelf : IFailureFactory<TSelf>
{
    static abstract TSelf CreateFailure(IReadOnlyList<Error> errors);
}
