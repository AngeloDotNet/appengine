namespace AppEngine.Tools.OperationResults;

/// <summary>
/// Represents the outcome of an operation.
/// </summary>
public interface IGenericResult
{
    /// <summary>
    /// Gets a value indicating whether the operation succeeded.
    /// </summary>
    bool Success { get; }
    /// <summary>
    /// Gets the reason of the failure, or <see cref="FailureReasons.None"/> on success.
    /// </summary>
    int FailureReason { get; }
    /// <summary>
    /// Gets the exception that caused the failure, if any.
    /// </summary>
    Exception? Error { get; }
    /// <summary>
    /// Gets the detail of the error.
    /// </summary>
    string? ErrorDetail { get; }
    /// <summary>
    /// Gets the message of the error.
    /// </summary>
    string? ErrorMessage { get; }
    /// <summary>
    /// Gets the validation errors, if any.
    /// </summary>
    IEnumerable<ValidationError>? ValidationErrors { get; }
}