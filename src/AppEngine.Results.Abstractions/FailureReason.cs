namespace AppEngine.Results;

/// <summary>
/// The reason why an operation failed.
/// </summary>
public enum FailureReason
{
    /// <summary>The operation succeeded.</summary>
    None,

    /// <summary>The request is malformed or has invalid parameters.</summary>
    BadRequest,

    /// <summary>One or more fields did not pass validation.</summary>
    Validation,

    /// <summary>A business rule was violated.</summary>
    BusinessRule,

    /// <summary>The caller is not authenticated.</summary>
    Unauthorized,

    /// <summary>The caller is not allowed to perform the operation.</summary>
    Forbidden,

    /// <summary>The requested item was not found.</summary>
    NotFound,

    /// <summary>The request is not acceptable.</summary>
    NotAcceptable,

    /// <summary>The operation timed out.</summary>
    Timeout,

    /// <summary>The operation conflicts with the current state of the resource.</summary>
    Conflict,

    /// <summary>The file is not supported.</summary>
    InvalidFile,

    /// <summary>A required service is not available.</summary>
    ServiceUnavailable,

    /// <summary>Any other failure.</summary>
    Generic
}
