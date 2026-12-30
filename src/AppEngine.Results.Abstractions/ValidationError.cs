namespace AppEngine.Results;

/// <summary>
/// A validation failure of a field.
/// </summary>
/// <param name="Name">The name of the field.</param>
/// <param name="Message">The error message, usually a translation key.</param>
public sealed record ValidationError(string Name, string Message);
