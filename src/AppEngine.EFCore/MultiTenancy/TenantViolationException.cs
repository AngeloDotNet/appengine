namespace AppEngine.EFCore.MultiTenancy;

/// <summary>
/// The exception thrown when a save writes tenant data without a current tenant or for another tenant.
/// </summary>
public sealed class TenantViolationException : InvalidOperationException
{
    /// <summary>
    /// Initializes a new instance with a default message.
    /// </summary>
    public TenantViolationException() : base("The operation is not allowed for the current tenant.")
    { }

    /// <summary>
    /// Initializes a new instance with the given message.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    public TenantViolationException(string message) : base(message)
    { }

    /// <summary>
    /// Initializes a new instance with the given message and cause.
    /// </summary>
    /// <param name="message">The message that describes the error.</param>
    /// <param name="innerException">The cause of this exception.</param>
    public TenantViolationException(string message, Exception innerException) : base(message, innerException)
    { }
}
