namespace AppEngine.Results;

// Dati di un fallimento, condivisi da Result e Result<T>: i controlli sugli argomenti stanno in un solo posto
internal sealed class Failure
{
    private Failure(FailureReason reason, string? errorKey, string? errorDetail, Exception? exception, IReadOnlyList<ValidationError> validationErrors)
    {
        Reason = reason;
        ErrorKey = errorKey;
        ErrorDetail = errorDetail;
        Exception = exception;
        ValidationErrors = validationErrors;
    }

    public FailureReason Reason { get; }

    public string? ErrorKey { get; }

    public string? ErrorDetail { get; }

    public Exception? Exception { get; }

    public IReadOnlyList<ValidationError> ValidationErrors { get; }

    public static Failure Create(FailureReason reason, string? errorKey, string? errorDetail)
        => new(Check(reason), errorKey, errorDetail, null, []);

    public static Failure Create(FailureReason reason, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return new(Check(reason), null, null, exception, []);
    }

    public static Failure Invalid(IEnumerable<ValidationError> errors, string? errorKey)
    {
        ArgumentNullException.ThrowIfNull(errors);

        ValidationError[] copy = [.. errors];

        if (copy.Length == 0 || copy.Contains(null!))
        {
            throw new ArgumentException("At least one validation error is required, and none can be null.", nameof(errors));
        }

        return new(FailureReason.Validation, errorKey, null, null, Array.AsReadOnly(copy));
    }

    private static FailureReason Check(FailureReason reason)
        => reason != FailureReason.None && Enum.IsDefined(reason)
            ? reason
            : throw new ArgumentOutOfRangeException(nameof(reason), reason, "A failure needs a defined reason other than None.");
}
