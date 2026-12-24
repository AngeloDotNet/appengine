using System.Diagnostics.CodeAnalysis;

namespace AppEngine.Tools.OperationResults;

/// <summary>
/// Represents the outcome of an operation that produces a content of type <typeparamref name="T"/>.
/// </summary>
public class Result<T> : IGenericResult<T>
{
    /// <summary>
    /// Gets a value indicating whether the operation succeeded.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Content))]
    public bool Success { get; }

    /// <summary>
    /// Gets the content of the result.
    /// </summary>
    public T? Content { get; }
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

    internal Result(bool success = true, T? content = default, int failureReason = FailureReasons.None, string? message = null, string? detail = null, Exception? error = null, IEnumerable<ValidationError>? validationErrors = null)
    {
        Success = success;
        Content = content;
        FailureReason = failureReason;
        ErrorMessage = message;
        ErrorDetail = detail;
        Error = error;
        ValidationErrors = validationErrors;
    }

    /// <summary>
    /// Gets the content of the result and tells whether the operation succeeded.
    /// </summary>
    /// <param name="content">When this method returns <see langword="true"/>, the content of the result.</param>
    /// <returns><see langword="true"/> if the operation succeeded.</returns>
    public bool TryGetContent([NotNullWhen(returnValue: true)] out T? content)
    {
        content = Content;
        return Success;
    }

    /// <summary>
    /// Creates a successful result.
    /// </summary>
    /// <param name="content">The content of the result.</param>
    /// <returns>A successful <see cref="Result{T}"/>.</returns>
    public static Result<T> Ok(T? content = default)
        => new(success: true, content);

    /// <summary>
    /// Creates a failed result with a single validation error.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="validationError">The validation error.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, ValidationError validationError)
        => new(false, failureReason: failureReason, validationErrors: [validationError]);

    /// <summary>
    /// Creates a failed result with a message and a single validation error.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="message">The message of the error.</param>
    /// <param name="validationError">The validation error.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, string? message, ValidationError validationError)
        => new(false, failureReason: failureReason, message: message, validationErrors: [validationError]);

    /// <summary>
    /// Creates a failed result with a message, a detail and a single validation error.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="message">The message of the error.</param>
    /// <param name="detail">The detail of the error.</param>
    /// <param name="validationError">The validation error.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, string? message, string? detail, ValidationError validationError)
        => new(false, failureReason: failureReason, message: message, detail: detail, validationErrors: [validationError]);

    /// <summary>
    /// Creates a failed result that carries a content and a single validation error.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="content">The content returned with the failure.</param>
    /// <param name="validationError">The validation error.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, T content, ValidationError validationError)
        => new(false, failureReason: failureReason, content: content, validationErrors: [validationError]);

    /// <summary>
    /// Creates a failed result caused by an exception, with a single validation error.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="error">The exception that caused the failure.</param>
    /// <param name="validationError">The validation error.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, Exception? error, ValidationError validationError)
        => new(false, failureReason: failureReason, error: error, validationErrors: [validationError]);

    /// <summary>
    /// Creates a failed result with optional validation errors.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="validationErrors">The validation errors, if any.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, IEnumerable<ValidationError>? validationErrors = null)
        => new(false, failureReason: failureReason, validationErrors: validationErrors);

    /// <summary>
    /// Creates a failed result with a message and optional validation errors.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="message">The message of the error.</param>
    /// <param name="validationErrors">The validation errors, if any.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, string? message, IEnumerable<ValidationError>? validationErrors = null)
        => new(false, failureReason: failureReason, message: message, validationErrors: validationErrors);

    /// <summary>
    /// Creates a failed result with a message, a detail and optional validation errors.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="message">The message of the error.</param>
    /// <param name="detail">The detail of the error.</param>
    /// <param name="validationErrors">The validation errors, if any.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, string? message, string? detail, IEnumerable<ValidationError>? validationErrors = null)
        => new(false, failureReason: failureReason, message: message, detail: detail, validationErrors: validationErrors);

    /// <summary>
    /// Creates a failed result that carries a content and optional validation errors.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="content">The content returned with the failure.</param>
    /// <param name="validationErrors">The validation errors, if any.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, T content, IEnumerable<ValidationError>? validationErrors = null)
        => new(false, failureReason: failureReason, content: content, validationErrors: validationErrors);

    /// <summary>
    /// Creates a failed result caused by an exception, with optional validation errors.
    /// </summary>
    /// <param name="failureReason">The reason of the failure.</param>
    /// <param name="error">The exception that caused the failure.</param>
    /// <param name="validationErrors">The validation errors, if any.</param>
    /// <returns>A failed <see cref="Result{T}"/>.</returns>
    public static Result<T> Fail(int failureReason, Exception? error, IEnumerable<ValidationError>? validationErrors = null)
        => new(false, failureReason: failureReason, error: error, validationErrors: validationErrors);

    /// <summary>
    /// Converts a value to a successful result that holds it as content.
    /// </summary>
    /// <param name="value">The content of the result.</param>
    /// <returns>A successful <see cref="Result{T}"/>.</returns>
    public static implicit operator Result<T>(T value)
        => Ok(value);

    /// <summary>
    /// Converts a result without content to a result of type <typeparamref name="T"/>, keeping the outcome and the error information.
    /// </summary>
    /// <param name="result">The result to convert.</param>
    /// <returns>The converted <see cref="Result{T}"/>.</returns>
    public static implicit operator Result<T>(Result result)
        => new(result.Success, default, result.FailureReason, result.ErrorMessage, result.ErrorDetail, result.Error, result.ValidationErrors);

    /// <summary>
    /// Returns whether the result is successful, so that it can be used with the <c>&amp;&amp;</c> operator.
    /// </summary>
    /// <param name="result">The result to evaluate.</param>
    /// <returns><see langword="true"/> if the result is successful.</returns>
    public static bool operator true(Result<T> result)
        => result.Success;

    /// <summary>
    /// Returns whether the result is failed, so that it can be used with the <c>||</c> operator.
    /// </summary>
    /// <param name="result">The result to evaluate.</param>
    /// <returns><see langword="true"/> if the result is not successful.</returns>
    public static bool operator false(Result<T> result)
        => !result.Success;

    /// <summary>
    /// Converts the result to a <see cref="bool"/> that is <see langword="true"/> when the operation succeeded.
    /// </summary>
    /// <param name="result">The result to convert.</param>
    /// <returns><see langword="true"/> if the result is successful.</returns>
    public static implicit operator bool(Result<T> result)
        => result.Success;
}