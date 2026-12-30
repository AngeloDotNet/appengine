namespace AppEngine.Results;

/// <summary>
/// The format of the validation errors in a problem details response.
/// </summary>
public enum ErrorResponseFormat
{
    /// <summary>An object with the messages grouped by field name.</summary>
    Default,

    /// <summary>A list of name and message pairs.</summary>
    List
}

/// <summary>
/// Settings of the conversion of operation results to HTTP responses.
/// </summary>
public sealed class ApiResultOptions
{
    /// <summary>The HTTP status code of each failure reason.</summary>
    public IDictionary<FailureReason, int> StatusCodesMapping { get; } =
        Enum.GetValues<FailureReason>().Where(reason => reason != FailureReason.None).ToDictionary(reason => reason, DefaultStatusCode);

    /// <summary>The format of the validation errors.</summary>
    public ErrorResponseFormat ErrorResponseFormat { get; set; }

    internal int StatusCodeFor(FailureReason reason)
        => StatusCodesMapping.TryGetValue(reason, out var statusCode) ? statusCode : DefaultStatusCode(reason);

    private static int DefaultStatusCode(FailureReason reason) => reason switch
    {
        FailureReason.BadRequest => StatusCodes.Status400BadRequest,
        FailureReason.Validation or FailureReason.BusinessRule => StatusCodes.Status422UnprocessableEntity,
        FailureReason.Unauthorized => StatusCodes.Status401Unauthorized,
        FailureReason.Forbidden => StatusCodes.Status403Forbidden,
        FailureReason.NotFound => StatusCodes.Status404NotFound,
        FailureReason.NotAcceptable => StatusCodes.Status406NotAcceptable,
        FailureReason.Timeout => StatusCodes.Status408RequestTimeout,
        FailureReason.Conflict => StatusCodes.Status409Conflict,
        FailureReason.InvalidFile => StatusCodes.Status415UnsupportedMediaType,
        FailureReason.ServiceUnavailable => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError
    };
}
