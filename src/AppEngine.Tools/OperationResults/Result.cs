using System.Diagnostics.CodeAnalysis;

namespace AppEngine.Tools.OperationResults;

/// <summary>
/// Represents the outcome of an operation that does not produce a content.
/// </summary>
public class Result : IGenericResult
{
    /// <summary>
    /// Gets a value indicating whether the operation succeeded.
    /// </summary>
    public bool Success { get; }
    /// <summary>
    /// Gets the reason of the failure, or <see cref="FailureReasons.None"/> on success.
    /// </summary>
    public int FailureReason { get; }
    /// <summary>
    /// Gets the exception that caused the failure, if any.
    /// </summary>
    public Exception? Error { get; }

    /// <summary>
    /// Gets a value indicating whether the result holds an exception.
    /// </summary>
    [MemberNotNullWhen(true, nameof(ErrorMessage))]
    public bool HasError => Error is not null;

    /// <summary>
    /// Gets the message of the error, which defaults to the message of the exception.
    /// </summary>
    public string? ErrorMessage => field ?? Error?.Message;
    /// <summary>
    /// Gets the detail of the error, which defaults to the message of the inner exception.
    /// </summary>
    public string? ErrorDetail => field ?? Error?.InnerException?.Message;
    /// <summary>
    /// Gets the validation errors, if any.
    /// </summary>
    public IEnumerable<ValidationError>? ValidationErrors { get; }

    internal Result(bool success = true, int failureReason = FailureReasons.None, string? message = null, string? detail = null, Exception? error = null, IEnumerable<ValidationError>? validationErrors = null)
    {
        Success = success;
        FailureReason = failureReason;
        ErrorMessage = message;
        ErrorDetail = detail;
        Error = error;
        ValidationErrors = validationErrors;
    }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <returns>A successful <see cref="Result"/>.</returns>
    public static Result Ok()
        => new(success: true);

    /// <summary>
    /// Creates a failed result with a single validation error.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="validationError">The validation error.</param>
    /// <returns>A failed <see cref="Result"/>.</returns>
    public static Result Fail(int failureReason, ValidationError validationError)
        => new(false, failureReason: failureReason, validationErrors: [validationError]);

    /// <summary>
    /// Creates a failed result with a message and a single validation error.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="message">The message of the error.</param>
    /// <param name="validationError">The validation error.</param>
    /// <returns>A failed <see cref="Result"/>.</returns>
    public static Result Fail(int failureReason, string? message, ValidationError validationError)
        => new(false, failureReason: failureReason, message: message, validationErrors: [validationError]);

    /// <summary>
    /// Creates a failed result with a message, a detail and a single validation error.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="message">The message of the error.</param>
    /// <param name="detail">The detail of the error.</param>
    /// <param name="validationError">The validation error.</param>
    /// <returns>A failed <see cref="Result"/>.</returns>
    public static Result Fail(int failureReason, string? message, string? detail, ValidationError validationError)
        => new(false, failureReason: failureReason, message: message, detail: detail, validationErrors: [validationError]);

    /// <summary>
    /// Creates a failed result caused by an exception, with a single validation error.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="error">The exception that caused the failure.</param>
    /// <param name="validationError">The validation error.</param>
    /// <returns>A failed <see cref="Result"/>.</returns>
    public static Result Fail(int failureReason, Exception? error, ValidationError validationError)
        => new(false, failureReason: failureReason, error: error, validationErrors: [validationError]);

    /// <summary>
    /// Creates a failed result with optional validation errors.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="validationErrors">The validation errors, if any.</param>
    /// <returns>A failed <see cref="Result"/>.</returns>
    public static Result Fail(int failureReason, IEnumerable<ValidationError>? validationErrors = null)
        => new(false, failureReason: failureReason, validationErrors: validationErrors);

    /// <summary>
    /// Creates a failed result with a message and optional validation errors.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="message">The message of the error.</param>
    /// <param name="validationErrors">The validation errors, if any.</param>
    /// <returns>A failed <see cref="Result"/>.</returns>
    public static Result Fail(int failureReason, string? message, IEnumerable<ValidationError>? validationErrors = null)
        => new(false, failureReason: failureReason, message: message, validationErrors: validationErrors);

    /// <summary>
    /// Creates a failed result with a message, a detail and optional validation errors.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="message">The message of the error.</param>
    /// <param name="detail">The detail of the error.</param>
    /// <param name="validationErrors">The validation errors, if any.</param>
    /// <returns>A failed <see cref="Result"/>.</returns>
    public static Result Fail(int failureReason, string? message, string? detail, IEnumerable<ValidationError>? validationErrors = null)
        => new(false, failureReason: failureReason, message: message, detail: detail, validationErrors: validationErrors);

    /// <summary>
    /// Creates a failed result caused by an exception, with optional validation errors.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="error">The exception that caused the failure.</param>
    /// <param name="validationErrors">The validation errors, if any.</param>
    /// <returns>A failed <see cref="Result"/>.</returns>
    public static Result Fail(int failureReason, Exception? error, IEnumerable<ValidationError>? validationErrors = null)
        => new(false, failureReason: failureReason, error: error, validationErrors: validationErrors);

    /// <summary>
    /// Returns whether the result is successful, so that it can be used with the <c>&amp;&amp;</c> operator.
    /// </summary>
    /// <param name="result">The result to evaluate.</param>
    /// <returns><see langword="true"/> if the result is successful.</returns>
    public static bool operator true(Result result)
        => result.Success;

    /// <summary>
    /// Returns whether the result is failed, so that it can be used with the <c>||</c> operator.
    /// </summary>
    /// <param name="result">The result to evaluate.</param>
    /// <returns><see langword="true"/> if the result is not successful.</returns>
    public static bool operator false(Result result)
        => !result.Success;

    /// <summary>
    /// Converts the result to a <see cref="bool"/> that is <see langword="true"/> when the operation succeeded.
    /// </summary>
    /// <param name="result">The result to convert.</param>
    /// <returns><see langword="true"/> if the result is successful.</returns>
    public static implicit operator bool(Result result)
        => result.Success;
}