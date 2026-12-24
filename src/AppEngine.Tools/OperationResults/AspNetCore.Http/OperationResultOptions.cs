using Microsoft.AspNetCore.Http;

namespace AppEngine.Tools.OperationResults.AspNetCore.Http;

/// <summary>
/// Options that control how operation results are converted to HTTP responses.
/// </summary>
public class OperationResultOptions
{
    /// <summary>
    /// Gets or sets the shape of the <c>errors</c> member in validation problem responses.
    /// </summary>
    public ErrorResponseFormat ErrorResponseFormat { get; set; } = ErrorResponseFormat.Default;
    /// <summary>
    /// Gets the mapping between failure reasons and HTTP status codes.
    /// </summary>
    public Dictionary<int, int> StatusCodesMapping { get; }
    /// <summary>
    /// Gets or sets a value indicating whether failure reasons are mapped to HTTP status codes.
    /// </summary>
    public bool MapStatusCodes { get; set; } = true;
    /// <summary>
    /// Gets or sets what happens when a failure reason has no mapping.
    /// </summary>
    public UnmappedFailureReasonBehavior UnmappedFailureReasonBehavior { get; set; } = UnmappedFailureReasonBehavior.UseDefaultStatusCode;
    /// <summary>
    /// Gets or sets the status code used for unmapped failure reasons when <see cref="UnmappedFailureReasonBehavior.UseDefaultStatusCode"/> is selected.
    /// </summary>
    public int UnmappedFailureReasonStatusCode { get; set; } = StatusCodes.Status501NotImplemented;

    /// <summary>
    /// Initializes a new instance of the <see cref="OperationResultOptions"/> class with the default status code mapping.
    /// </summary>
    public OperationResultOptions()
    {
        StatusCodesMapping = new Dictionary<int, int>
        {
            [FailureReasons.None] = StatusCodes.Status200OK,
            [FailureReasons.ClientError] = StatusCodes.Status400BadRequest,
            [FailureReasons.Unauthorized] = StatusCodes.Status401Unauthorized,
            [FailureReasons.Forbidden] = StatusCodes.Status403Forbidden,
            [FailureReasons.ItemNotFound] = StatusCodes.Status404NotFound,
            [FailureReasons.InvalidRequest] = StatusCodes.Status406NotAcceptable,
            [FailureReasons.Timeout] = StatusCodes.Status408RequestTimeout,
            [FailureReasons.Conflict] = StatusCodes.Status409Conflict,
            [FailureReasons.InvalidFile] = StatusCodes.Status415UnsupportedMediaType,
            [FailureReasons.InvalidContent] = StatusCodes.Status422UnprocessableEntity,
            [FailureReasons.DatabaseError] = StatusCodes.Status500InternalServerError,
            [FailureReasons.NetworkError] = StatusCodes.Status500InternalServerError,
            [FailureReasons.ServiceUnavailable] = StatusCodes.Status503ServiceUnavailable,
            [FailureReasons.GenericError] = StatusCodes.Status500InternalServerError
        };
    }

    internal int GetStatusCode(int failureReason, int? defaultStatusCode = null)
    {
        if (!StatusCodesMapping.TryGetValue(failureReason, out var statusCode))
        {
            statusCode = UnmappedFailureReasonBehavior switch
            {
                UnmappedFailureReasonBehavior.UseDefaultStatusCode => defaultStatusCode.GetValueOrDefault(UnmappedFailureReasonStatusCode),
                _ => failureReason
            };
        }

        return statusCode;
    }
}