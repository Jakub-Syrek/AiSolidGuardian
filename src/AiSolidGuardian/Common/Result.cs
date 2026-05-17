namespace AiSolidGuardian.Common;

/// <summary>
/// Discriminated union representing either a successful value of type
/// <typeparamref name="T"/> or a failure with an error message.
/// </summary>
/// <typeparam name="T">Type of the success value.</typeparam>
public readonly record struct Result<T>
{
    private Result(bool isSuccess, T? value, string? error)
    {
        IsSuccess = isSuccess;
        _value = value;
        Error = error;
    }

    private readonly T? _value;

    /// <summary>True when the result represents success.</summary>
    public bool IsSuccess { get; }

    /// <summary>True when the result represents failure.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>Error message when <see cref="IsFailure"/> is true; otherwise null.</summary>
    public string? Error { get; }

    /// <summary>
    /// Returns the success value. Throws <see cref="InvalidOperationException"/>
    /// if invoked on a failed result.
    /// </summary>
    public T Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException($"Cannot access Value on a failed result: {Error}");

    /// <summary>Create a successful result wrapping the supplied value.</summary>
    /// <param name="value">The success value.</param>
    public static Result<T> Success(T value) => new(true, value, null);

    /// <summary>Create a failed result with the supplied error message.</summary>
    /// <param name="error">Human-readable error description.</param>
    public static Result<T> Failure(string error) => new(false, default, error);
}
