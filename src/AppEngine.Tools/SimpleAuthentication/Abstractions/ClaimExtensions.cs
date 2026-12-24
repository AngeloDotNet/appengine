using System.ComponentModel;
using System.Security.Claims;

namespace AppEngine.Tools.SimpleAuthentication.Abstractions;

/// <summary>
/// Provides extension methods to work with claims.
/// </summary>
public static class ClaimExtensions
{
    extension(IList<Claim> claims)
    {
        /// <summary>
        /// Replaces the first claim of the given type, or adds it when missing.
        /// </summary>
        /// <param name="type">The claim type.</param>
        /// <param name="value">The new claim value.</param>
        public void Update(string type, string value)
        {
            claims.Remove(type);
            claims.Add(new Claim(type, value));
        }

        /// <summary>
        /// Removes the first claim of the given type.
        /// </summary>
        /// <param name="type">The claim type.</param>
        /// <returns><see langword="true"/> if a claim was removed.</returns>
        public bool Remove(string type)
        {
            var claim = claims.FirstOrDefault(c => c.Type == type);
            return claims.Remove(claim!);
        }
    }

    extension(ClaimsPrincipal user)
    {
        /// <summary>
        /// Gets the values of all the claims of the given type.
        /// </summary>
        /// <param name="type">The claim type.</param>
        /// <returns>The claim values.</returns>
        public IEnumerable<string?> GetClaimValues(string type) => user.GetClaimValues<string>(type);

        /// <summary>
        /// Gets the values of all the claims of the given type, converted to <typeparamref name="T"/>.
        /// </summary>
        /// <param name="type">The claim type.</param>
        /// <returns>The converted claim values.</returns>
        public IEnumerable<T?> GetClaimValues<T>(string type)
        {
            var value = user.FindAll(type).Select(c => Convert<T>(c.Value)).ToList();
            return value;
        }

        /// <summary>
        /// Gets the value of the first claim of the given type.
        /// </summary>
        /// <param name="type">The claim type.</param>
        /// <returns>The claim value, or <see langword="null"/> when the claim is missing.</returns>
        public string? GetClaimValue(string type) => user.GetClaimValue<string>(type);

        /// <summary>
        /// Gets the value of the first claim of the given type, converted to <typeparamref name="T"/>.
        /// </summary>
        /// <param name="type">The claim type.</param>
        /// <returns>The converted claim value, or the default value when the claim is missing.</returns>
        public T? GetClaimValue<T>(string type)
        {
            var value = user.FindFirstValue(type);

            if (value is null)
            {
                return default;
            }

            return Convert<T>(value);
        }

        /// <summary>
        /// Determines whether the user has a claim of the given type.
        /// </summary>
        /// <param name="type">The claim type.</param>
        /// <returns><see langword="true"/> if the claim exists.</returns>
        public bool HasClaim(string type)
        {
            var hasClaim = user.Claims.Any(c => c.Type == type);
            return hasClaim;
        }
    }

    private static T? Convert<T>(string value) => (T?)TypeDescriptor.GetConverter(typeof(T)).ConvertFromInvariantString(value);
}