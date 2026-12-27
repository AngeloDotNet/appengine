using Microsoft.AspNetCore.Http;

namespace AppEngine.Validations.Validation;

/// <summary>
/// Options that control how validation failures are reported.
/// </summary>
public class ValidationOptions
{
    /// <summary>
    /// Gets or sets the shape of the <c>errors</c> member in the validation problem response.
    /// </summary>
    public ErrorResponseFormat ErrorResponseFormat { get; set; }
    /// <summary>
    /// Gets or sets a factory that builds the title of the validation problem response; the translation key
    /// <c>ERROR_VALIDATION</c> is used when it is <see langword="null"/>.
    /// </summary>
    public Func<EndpointFilterInvocationContext, IDictionary<string, string[]>, string>? ValidationErrorTitleMessageFactory { get; set; }
}