using System.Diagnostics.CodeAnalysis;

namespace Origin.BuildingBlocks.Results;

/// <summary>
/// Outcome of an operation without a value: either <see cref="Ok"/> or <see cref="Fail"/>.
/// The default value has no case and cannot be used as an outcome.
/// </summary>
public readonly union Result(Result.Ok, Result.Fail) : IResult, IFailureFactory<Result>
{
    internal const string UninitializedMessage = "The result has no outcome.";

    private static readonly Ok Succeeded = new();

    public bool IsSuccess => this switch
    {
        Ok => true,
        Fail => false,
        null => throw new InvalidOperationException(UninitializedMessage)
    };

    public bool IsFailure => !IsSuccess;

    public IReadOnlyList<Error> Errors => this switch
    {
        Ok => [],
        Fail fail => fail.Errors,
        null => throw new InvalidOperationException(UninitializedMessage)
    };

    public static Result Success() => Succeeded;

    public static Result Failure(Error error) => new Fail([error]);

    public static Result Failure(params Error[] errors) => new Fail(errors);

    public static Result Failure(IEnumerable<Error> errors) => new Fail([.. errors]);

    public static implicit operator Result(Error error) => Failure(error);

    static Result IFailureFactory<Result>.CreateFailure(IReadOnlyList<Error> errors) => new Fail(errors);

    public TOut Match<TOut>(Func<TOut> onSuccess, Func<IReadOnlyList<Error>, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return this switch
        {
            Ok => onSuccess(),
            Fail fail => onFailure(fail.Errors),
            null => throw new InvalidOperationException(UninitializedMessage)
        };
    }

    public sealed record Ok;

    public sealed record Fail
    {
        public Fail(IReadOnlyList<Error> errors)
        {
            ArgumentNullException.ThrowIfNull(errors);
            if (errors.Count == 0)
                throw new ArgumentException("A failure needs at least one error.", nameof(errors));
            Errors = [.. errors];
        }

        public IReadOnlyList<Error> Errors { get; }
    }
}

/// <summary>
/// Outcome of an operation with a value: either <see cref="Ok"/> or <see cref="Fail"/>.
/// The default value has no case and cannot be used as an outcome.
/// </summary>
public readonly union Result<TValue>(Result<TValue>.Ok, Result<TValue>.Fail) : IResult, IFailureFactory<Result<TValue>>
{
    public bool IsSuccess => this switch
    {
        Ok => true,
        Fail => false,
        null => throw new InvalidOperationException(Result.UninitializedMessage)
    };

    public bool IsFailure => !IsSuccess;

    public IReadOnlyList<Error> Errors => this switch
    {
        Ok => [],
        Fail fail => fail.Errors,
        null => throw new InvalidOperationException(Result.UninitializedMessage)
    };

    public static Result<TValue> Success(TValue value) => new Ok(value);

    public static Result<TValue> Failure(Error error) => new Fail([error]);

    public static Result<TValue> Failure(params Error[] errors) => new Fail(errors);

    public static Result<TValue> Failure(IEnumerable<Error> errors) => new Fail([.. errors]);

    public static implicit operator Result<TValue>(TValue value) => new Ok(value);

    public static implicit operator Result<TValue>(Error error) => Failure(error);

    static Result<TValue> IFailureFactory<Result<TValue>>.CreateFailure(IReadOnlyList<Error> errors) => new Fail(errors);

    public TOut Match<TOut>(Func<TValue, TOut> onSuccess, Func<IReadOnlyList<Error>, TOut> onFailure)
    {
        ArgumentNullException.ThrowIfNull(onSuccess);
        ArgumentNullException.ThrowIfNull(onFailure);
        return this switch
        {
            Ok ok => onSuccess(ok.Value),
            Fail fail => onFailure(fail.Errors),
            null => throw new InvalidOperationException(Result.UninitializedMessage)
        };
    }

    public Result<TOut> Map<TOut>(Func<TValue, TOut> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return this switch
        {
            Ok ok => Result<TOut>.Success(map(ok.Value)),
            Fail fail => Result<TOut>.Failure(fail.Errors),
            null => throw new InvalidOperationException(Result.UninitializedMessage)
        };
    }

    public bool TryGetValue([MaybeNullWhen(false)] out TValue value)
    {
        if (this is Ok ok)
        {
            value = ok.Value;
            return true;
        }

        if (this is null)
            throw new InvalidOperationException(Result.UninitializedMessage);

        value = default;
        return false;
    }

    public sealed record Ok(TValue Value);

    public sealed record Fail
    {
        public Fail(IReadOnlyList<Error> errors)
        {
            ArgumentNullException.ThrowIfNull(errors);
            if (errors.Count == 0)
                throw new ArgumentException("A failure needs at least one error.", nameof(errors));
            Errors = [.. errors];
        }

        public IReadOnlyList<Error> Errors { get; }
    }
}
