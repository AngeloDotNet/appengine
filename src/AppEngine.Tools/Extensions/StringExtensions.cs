using System.Diagnostics.CodeAnalysis;

namespace AppEngine.Tools.Extensions;

/// <summary>
/// Provides extension methods for <see cref="string"/>.
/// </summary>
public static class StringExtensions
{
    extension(string? a)
    {
        /// <summary>
        /// Compares two strings ignoring case, using ordinal rules.
        /// </summary>
        /// <param name="b">The string to compare with.</param>
        /// <returns><see langword="true"/> if the strings are equal ignoring case.</returns>
        public bool EqualsIgnoreCase(string? b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }

    extension(string? input)
    {
        /// <summary>
        /// Determines whether the string starts with the value, ignoring case.
        /// </summary>
        /// <param name="value">The prefix to look for.</param>
        /// <returns><see langword="true"/> if the string starts with the value; <see langword="false"/> also when the string is <see langword="null"/>.</returns>
        public bool StartsWithIgnoreCase(string value) => input?.StartsWith(value, StringComparison.OrdinalIgnoreCase) ?? false;

        /// <summary>
        /// Determines whether the string ends with the value, ignoring case.
        /// </summary>
        /// <param name="value">The suffix to look for.</param>
        /// <returns><see langword="true"/> if the string ends with the value; <see langword="false"/> also when the string is <see langword="null"/>.</returns>
        public bool EndsWithIgnoreCase(string value) => input?.EndsWith(value, StringComparison.OrdinalIgnoreCase) ?? false;

        /// <summary>
        /// Determines whether the string contains the value, ignoring case.
        /// </summary>
        /// <param name="value">The text to look for.</param>
        /// <returns><see langword="true"/> if the string contains the value; <see langword="false"/> also when the string is <see langword="null"/>.</returns>
        public bool ContainsIgnoreCase(string value) => input?.Contains(value, StringComparison.OrdinalIgnoreCase) ?? false;

        /// <summary>
        /// Returns the string, or <see langword="null"/> when it is null, empty or white space.
        /// </summary>
        /// <returns>The original string or <see langword="null"/>.</returns>
        [return: NotNullIfNotNull(nameof(input))]
        public string? GetValueOrDefault() => input.GetValueOrDefault(defaultValue: default, whiteSpaceAsEmpty: true);

        /// <summary>
        /// Returns the string, or the default value when it is null, empty or white space.
        /// </summary>
        /// <param name="defaultValue">The value to return in place of an empty string.</param>
        /// <returns>The original string or <paramref name="defaultValue"/>.</returns>
        [return: NotNullIfNotNull(nameof(input))]
        [return: NotNullIfNotNull(nameof(defaultValue))]
        public string? GetValueOrDefault(string? defaultValue) => input.GetValueOrDefault(defaultValue, whiteSpaceAsEmpty: true);

        /// <summary>
        /// Returns the string, or the default value when it is considered empty.
        /// </summary>
        /// <param name="defaultValue">The value to return in place of an empty string.</param>
        /// <param name="whiteSpaceAsEmpty">Whether a string made only of white space is considered empty.</param>
        /// <returns>The original string or <paramref name="defaultValue"/>.</returns>
        [return: NotNullIfNotNull(nameof(input))]
        [return: NotNullIfNotNull(nameof(defaultValue))]
        public string? GetValueOrDefault(string? defaultValue, bool whiteSpaceAsEmpty)
            => whiteSpaceAsEmpty ? (string.IsNullOrWhiteSpace(input) ? defaultValue : input) : (string.IsNullOrEmpty(input) ? defaultValue : input);
    }

    extension(string input)
    {
        /// <summary>
        /// Replaces every occurrence of the pattern, ignoring case.
        /// </summary>
        /// <param name="pattern">The text to look for; it is matched literally.</param>
        /// <param name="replacement">The replacement text.</param>
        /// <returns>The string with the replacements applied.</returns>
        public string ReplaceIgnoreCase(string pattern, string replacement)
            // Un pattern vuoto non sostituisce nulla: string.Replace lancerebbe un'eccezione.
            => string.IsNullOrEmpty(pattern) ? input : input.Replace(pattern, replacement, StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Converts the first character to upper case.
        /// </summary>
        /// <returns>The string with its first character in upper case, or an empty string when the input is empty.</returns>
        public string FirstCharToUpper()
            => string.IsNullOrEmpty(input)
                ? string.Empty
                : string.Create(input.Length, input, static (span, source) =>
                {
                    source.CopyTo(span);
                    span[0] = char.ToUpperInvariant(span[0]);
                });
    }

    extension([NotNullWhen(true)] string? input)
    {
        /// <summary>
        /// Determines whether the string has a value, treating null, empty and white space as no value.
        /// </summary>
        /// <returns><see langword="true"/> if the string has a value.</returns>
        public bool HasValue()
            => input.HasValue(allowEmptyString: false, whiteSpaceAsEmpty: true);

        /// <summary>
        /// Determines whether the string has a value. White space counts as no value only when empty strings are not allowed.
        /// </summary>
        /// <param name="allowEmptyString">Whether any non-null string, empty or white space included, counts as a value.</param>
        /// <returns><see langword="true"/> if the string has a value.</returns>
        public bool HasValue(bool allowEmptyString)
            => input.HasValue(allowEmptyString, whiteSpaceAsEmpty: true);

        /// <summary>
        /// Determines whether the string has a value.
        /// </summary>
        /// <param name="allowEmptyString">Whether any non-null string, empty or white space included, counts as a value.</param>
        /// <param name="whiteSpaceAsEmpty">Whether a string made only of white space is considered empty; ignored when <paramref name="allowEmptyString"/> is <see langword="true"/>.</param>
        /// <returns><see langword="true"/> if the string has a value.</returns>
        public bool HasValue(bool allowEmptyString, bool whiteSpaceAsEmpty)
            => allowEmptyString ? input is not null : whiteSpaceAsEmpty ? !string.IsNullOrWhiteSpace(input) : !string.IsNullOrEmpty(input);
    }
}