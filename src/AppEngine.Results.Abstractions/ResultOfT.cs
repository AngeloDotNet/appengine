using System.Diagnostics.CodeAnalysis;

namespace AppEngine.Results;

/// <summary>
/// The outcome of an operation that returns a content.
/// </summary>
/// <typeparam name="T">The type of the content.</typeparam>
public sealed class Result<T> : IGenericResult<T>
{
    // Per un tipo valore il contenuto mancante vale default (0, false): da solo non si distingue da un contenuto vero
    private bool IsEmpty { get; init; }

    internal Result(T? content, Failure? failure)
    {
        Content = content;
        Failure = failure;
    }

    internal Failure? Failure { get; }

    /// <inheritdoc />
    public T? Content { get; }

    /// <inheritdoc />
    public bool Success => Failure is null;

    /// <inheritdoc />
    public FailureReason FailureReason => Failure?.Reason ?? FailureReason.None;

    /// <inheritdoc />
    public string? ErrorKey => Failure?.ErrorKey;

    /// <inheritdoc />
    public string? ErrorDetail => Failure?.ErrorDetail;

    /// <inheritdoc />
    public Exception? Exception => Failure?.Exception;

    /// <inheritdoc />
    public IReadOnlyList<ValidationError> ValidationErrors => Failure?.ValidationErrors ?? [];

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="content">The content of the result.</param>
    /// <returns>The successful result.</returns>
    public static Result<T> Ok(T content) => new(content, null);

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="reason">The reason of the failure.</param>
    /// <param name="errorKey">The translation key that describes the failure.</param>
    /// <param name="errorDetail">A further description, which is safe to send to the caller.</param>
    /// <returns>The failed result.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The reason is <see cref="FailureReason.None"/> or is not defined.</exception>
    public static Result<T> Fail(FailureReason reason, string? errorKey = null, string? errorDetail = null)
        => Failed(Failure.Create(reason, errorKey, errorDetail));

    /// <summary>
    /// Creates a failed result caused by an exception.
    /// </summary>
    /// <param name="reason">The reason of the failure.</param>
    /// <param name="exception">The exception, meant for logs only.</param>
    /// <returns>The failed result.</returns>
    /// <exception cref="ArgumentNullException">The exception is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The reason is <see cref="FailureReason.None"/> or is not defined.</exception>
    public static Result<T> Fail(FailureReason reason, Exception exception)
        => Failed(Failure.Create(reason, exception));

    /// <summary>
    /// Creates a result that failed validation.
    /// </summary>
    /// <param name="errors">The validation errors; at least one.</param>
    /// <param name="errorKey">The translation key that describes the failure.</param>
    /// <returns>The failed result.</returns>
    /// <exception cref="ArgumentException">There are no errors, or one of them is null.</exception>
    public static Result<T> Invalid(IEnumerable<ValidationError> errors, string? errorKey = null)
        => Failed(Failure.Invalid(errors, errorKey));

    /// <inheritdoc />
    public bool TryGetContent([NotNullWhen(true)] out T? content)
    {
        content = Content;

        return Success && !IsEmpty && content is not null;
    }

    /// <summary>
    /// Wraps a content in a successful result.
    /// </summary>
    /// <param name="content">The content of the result.</param>
    public static implicit operator Result<T>(T content) => Ok(content);

    /// <summary>
    /// Converts a result without content, keeping its outcome.
    /// </summary>
    /// <param name="result">The result to convert.</param>
    public static implicit operator Result<T>(Result result)
    {
        ArgumentNullException.ThrowIfNull(result);

        return Empty(result.Failure);
    }

    internal static Result<T> Empty(Failure? failure) => new(default, failure) { IsEmpty = true };

    private static Result<T> Failed(Failure failure) => new(default, failure);
}
