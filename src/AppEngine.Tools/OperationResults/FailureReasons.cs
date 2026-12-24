namespace AppEngine.Tools.OperationResults;

/// <summary>
/// Defines the standard failure reasons of an operation result.
/// </summary>
public static class FailureReasons
{
    /// <summary>
    /// No failure.
    /// </summary>
    public const int None = 0;
    /// <summary>
    /// The request is wrong because of a client error.
    /// </summary>
    public const int ClientError = 1;
    /// <summary>
    /// The caller is not authenticated.
    /// </summary>
    public const int Unauthorized = 2;
    /// <summary>
    /// The caller is not allowed to perform the operation.
    /// </summary>
    public const int Forbidden = 3;
    /// <summary>
    /// The requested item was not found.
    /// </summary>
    public const int ItemNotFound = 4;
    /// <summary>
    /// The request is not valid.
    /// </summary>
    public const int InvalidRequest = 5;
    /// <summary>
    /// The operation timed out.
    /// </summary>
    public const int Timeout = 6;
    /// <summary>
    /// The operation conflicts with the current state of the resource.
    /// </summary>
    public const int Conflict = 7;
    /// <summary>
    /// The file is not valid.
    /// </summary>
    public const int InvalidFile = 8;
    /// <summary>
    /// The content is not valid.
    /// </summary>
    public const int InvalidContent = 9;
    /// <summary>
    /// A database error occurred.
    /// </summary>
    public const int DatabaseError = 10;
    /// <summary>
    /// A network error occurred.
    /// </summary>
    public const int NetworkError = 11;
    /// <summary>
    /// The service is not available.
    /// </summary>
    public const int ServiceUnavailable = 12;
    /// <summary>
    /// A generic error occurred.
    /// </summary>
    public const int GenericError = 1000;
}