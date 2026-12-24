namespace AppEngine.Tools.OperationResults;

/// <summary>
/// Describes a validation error of a single field.
/// </summary>
/// <param name="Name">The name of the field that failed validation.</param>
/// <param name="Message">The validation message.</param>
public record class ValidationError(string Name, string Message);