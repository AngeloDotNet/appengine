namespace AppEngine.Tools.OperationResults.AspNetCore.Http;

/// <summary>
/// Specifies how a failure reason without a status code mapping is converted.
/// </summary>
public enum UnmappedFailureReasonBehavior
{
    /// <summary>
    /// Use <see cref="OperationResultOptions.UnmappedFailureReasonStatusCode"/> as the status code.
    /// </summary>
    UseDefaultStatusCode,
    /// <summary>
    /// Use the failure reason itself as the status code.
    /// </summary>
    UseFailureReason
}