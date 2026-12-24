using System.Diagnostics.CodeAnalysis;

namespace AppEngine.Tools.OperationResults;

/// <summary>
/// Represents the outcome of an operation that produces a content.
/// </summary>
public interface IGenericResult<T> : IGenericResult
{
    /// <summary>
    /// Gets the content of the result.
    /// </summary>
    public T? Content { get; }
    /// <summary>
    /// Gets the content of the result and tells whether the operation succeeded.
    /// </summary>
    /// <param name="content">When this method returns <see langword="true"/>, the content of the result.</param>
    /// <returns><see langword="true"/> if the operation succeeded.</returns>
    public bool TryGetContent([NotNullWhen(returnValue: true)] out T? content);
}