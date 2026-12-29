namespace AppEngine.Licensing.Authorization;

/// <summary>
/// Requires a licensed feature on a controller, an action or an endpoint.
/// </summary>
/// <remarks>
/// The default authorization policy applies too, so an anonymous request is challenged.
/// When more than one feature is required, the user needs all of them.
/// </remarks>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequireFeatureAttribute : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    /// <summary>
    /// Initializes the attribute.
    /// </summary>
    /// <param name="feature">The code of the required feature.</param>
    /// <exception cref="ArgumentException">The code is <see langword="null"/>, empty or blank.</exception>
    public RequireFeatureAttribute(string feature)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(feature);

        Feature = feature;
    }

    /// <summary>
    /// Gets the code of the required feature.
    /// </summary>
    public string Feature { get; }

    /// <summary>
    /// Returns the requirement evaluated by the authorization: the attribute itself.
    /// </summary>
    /// <returns>The requirements of the attribute.</returns>
    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}
