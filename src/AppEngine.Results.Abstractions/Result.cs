namespace AppEngine.Results;

/// <summary>
/// The outcome of an operation without content.
/// </summary>
public sealed class Result : IGenericResult
{
    private static readonly Result Succeeded = new(null);

    private Result(Failure? failure) => Failure = failure;

    internal Failure? Failure { get; }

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
    /// <returns>The successful result.</returns>
    public static Result Ok() => Succeeded;

    /// <summary>
    /// Creates a failed result.
    /// </summary>
    /// <param name="reason">The reason of the failure.</param>
    /// <param name="errorKey">The translation key that describes the failure.</param>
    /// <param name="errorDetail">A further description, which is safe to send to the caller.</param>
    /// <returns>The failed result.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The reason is <see cref="FailureReason.None"/> or is not defined.</exception>
    public static Result Fail(FailureReason reason, string? errorKey = null, string? errorDetail = null)
        => new(Failure.Create(reason, errorKey, errorDetail));

    /// <summary>
    /// Creates a failed result caused by an exception.
    /// </summary>
    /// <param name="reason">The reason of the failure.</param>
    /// <param name="exception">The exception, meant for logs only.</param>
    /// <returns>The failed result.</returns>
    /// <exception cref="ArgumentNullException">The exception is null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The reason is <see cref="FailureReason.None"/> or is not defined.</exception>
    public static Result Fail(FailureReason reason, Exception exception)
        => new(Failure.Create(reason, exception));

    /// <summary>
    /// Creates a result that failed validation.
    /// </summary>
    /// <param name="errors">The validation errors; at least one.</param>
    /// <param name="errorKey">The translation key that describes the failure.</param>
    /// <returns>The failed result.</returns>
    /// <exception cref="ArgumentException">There are no errors, or one of them is null.</exception>
    public static Result Invalid(IEnumerable<ValidationError> errors, string? errorKey = null)
        => new(Failure.Invalid(errors, errorKey));
}
