namespace AppEngine.Results;

/// <summary>
/// Translation keys used as problem details title when a failure does not provide one.
/// </summary>
public static class ErrorKeys
{
    /// <summary>The request is malformed or has invalid parameters.</summary>
    public const string BadRequest = "ERROR_BAD_REQUEST";

    /// <summary>One or more fields did not pass validation.</summary>
    public const string Validation = "ERROR_VALIDATION";

    /// <summary>The caller is not authenticated.</summary>
    public const string Unauthorized = "ERROR_UNAUTHORIZED";

    /// <summary>The caller is not allowed to perform the operation.</summary>
    public const string Forbidden = "ERROR_FORBIDDEN";

    /// <summary>The requested item was not found.</summary>
    public const string NotFound = "ERROR_NOT_FOUND";

    /// <summary>The request is not acceptable.</summary>
    public const string InvalidRequest = "ERROR_INVALID_REQUEST";

    /// <summary>The operation timed out.</summary>
    public const string Timeout = "ERROR_TIMEOUT";

    /// <summary>The operation conflicts with the current state of the resource.</summary>
    public const string Conflict = "ERROR_CONFLICT";

    /// <summary>The file is not supported.</summary>
    public const string InvalidFile = "ERROR_INVALID_FILE";

    /// <summary>A business rule was violated.</summary>
    public const string BusinessRule = "ERROR_BUSINESS_RULE";

    /// <summary>The service is not available.</summary>
    public const string ServiceUnavailable = "ERROR_SERVICE_UNAVAILABLE";

    /// <summary>Any other failure.</summary>
    public const string Generic = "ERROR_GENERIC";

    internal static string For(FailureReason failureReason) => failureReason switch
    {
        FailureReason.BadRequest => BadRequest,
        FailureReason.Validation => Validation,
        FailureReason.BusinessRule => BusinessRule,
        FailureReason.Unauthorized => Unauthorized,
        FailureReason.Forbidden => Forbidden,
        FailureReason.NotFound => NotFound,
        FailureReason.NotAcceptable => InvalidRequest,
        FailureReason.Timeout => Timeout,
        FailureReason.Conflict => Conflict,
        FailureReason.InvalidFile => InvalidFile,
        FailureReason.ServiceUnavailable => ServiceUnavailable,
        _ => Generic
    };
}
