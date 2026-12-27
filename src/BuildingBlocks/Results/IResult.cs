namespace Origin.BuildingBlocks.Results;

/// <summary>What every result exposes without knowing its value type. <see cref="Errors"/> is empty on success.</summary>
public interface IResult
{
    bool IsSuccess { get; }

    bool IsFailure { get; }

    IReadOnlyList<Error> Errors { get; }
}
