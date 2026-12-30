using System.Diagnostics.CodeAnalysis;

namespace AppEngine.Results;

/// <summary>
/// The outcome of an operation.
/// </summary>
public interface IGenericResult
{
    /// <summary>Whether the operation succeeded.</summary>
    bool Success { get; }

    /// <summary>The reason of the failure; <see cref="FailureReason.None"/> on success.</summary>
    FailureReason FailureReason { get; }

    /// <summary>The translation key that describes the failure.</summary>
    string? ErrorKey { get; }

    /// <summary>A further description of the failure, which is safe to send to the caller.</summary>
    string? ErrorDetail { get; }

    /// <summary>The exception that caused the failure. It is meant for logs and must never be sent to the caller.</summary>
    Exception? Exception { get; }

    /// <summary>The validation errors; empty when there are none.</summary>
    IReadOnlyList<ValidationError> ValidationErrors { get; }
}

/// <summary>
/// The outcome of an operation that returns a content.
/// </summary>
/// <typeparam name="T">The type of the content.</typeparam>
public interface IGenericResult<T> : IGenericResult
{
    /// <summary>The content of a successful operation. Without a content, a value type reads as its default: use <see cref="TryGetContent"/> to tell them apart.</summary>
    T? Content { get; }

    /// <summary>
    /// Gets the content of a successful operation.
    /// </summary>
    /// <param name="content">The content.</param>
    /// <returns><see langword="true"/> when the operation succeeded and has a content.</returns>
    bool TryGetContent([NotNullWhen(true)] out T? content);
}
