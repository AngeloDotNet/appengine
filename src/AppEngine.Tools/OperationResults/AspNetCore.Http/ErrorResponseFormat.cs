namespace AppEngine.Tools.OperationResults.AspNetCore.Http;

/// <summary>
/// Specifies the shape of the <c>errors</c> member in a validation problem response.
/// </summary>
public enum ErrorResponseFormat
{
    /// <summary>
    /// Errors are grouped by property name in a dictionary.
    /// </summary>
    Default,
    /// <summary>
    /// Errors are returned as a flat list of name and message pairs.
    /// </summary>
    List
}