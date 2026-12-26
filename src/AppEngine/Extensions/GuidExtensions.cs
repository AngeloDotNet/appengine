using System.Diagnostics.CodeAnalysis;
using AppEngine.Enums;

namespace AppEngine.Extensions;

/// <summary>
/// Provides extension methods for <see cref="Guid"/> and nullable <see cref="Guid"/> values.
/// </summary>
public static class GuidExtensions
{
    extension(Guid input)
    {
        /// <summary>
        /// Determines whether the value is <see cref="Guid.Empty"/>.
        /// </summary>
        /// <returns><see langword="true"/> if the value is empty.</returns>
        public bool IsEmpty() => input == Guid.Empty;

        /// <summary>
        /// Determines whether the value is not <see cref="Guid.Empty"/>.
        /// </summary>
        /// <returns><see langword="true"/> if the value is not empty.</returns>
        public bool IsNotEmpty() => !input.IsEmpty();

        /// <summary>
        /// Determines whether the value is not <see cref="Guid.Empty"/>.
        /// </summary>
        /// <returns><see langword="true"/> if the value is not empty.</returns>
        public bool HasValue() => !input.IsEmpty();

        /// <summary>
        /// Returns the value, or a new version 4 GUID when the value is empty.
        /// </summary>
        /// <returns>The original value or a new GUID.</returns>
        public Guid GetValueOrCreateNew() => input.IsEmpty() ? Guid.NewGuid() : input;

        /// <summary>
        /// Returns the value, or the default when the value is empty.
        /// </summary>
        /// <param name="defaultValue">The GUID to return when the value is empty.</param>
        /// <returns>The original value or <paramref name="defaultValue"/>.</returns>
        public Guid GetValueOrDefault(Guid defaultValue) => input.IsEmpty() ? defaultValue : input;

        /// <summary>
        /// Returns the value, or a new GUID of the requested version when the value is empty.
        /// </summary>
        /// <param name="guidVersion">The version of the GUID to create.</param>
        /// <returns>The original value or a new GUID.</returns>
        public Guid GetValueOrCreateNew(GuidVersion guidVersion)
            => input.IsEmpty() ? guidVersion switch
            {
                GuidVersion.Version7 => Guid.CreateVersion7(),
                _ => Guid.NewGuid()
            } : input;
    }

    extension([NotNullWhen(false)] Guid? input)
    {
        /// <summary>
        /// Determines whether the value is <see langword="null"/> or <see cref="Guid.Empty"/>.
        /// </summary>
        /// <returns><see langword="true"/> if the value is <see langword="null"/> or empty.</returns>
        public bool IsEmpty() => input.GetValueOrDefault() == Guid.Empty;
    }

    extension([NotNullWhen(true)] Guid? input)
    {
        /// <summary>
        /// Determines whether the value is neither <see langword="null"/> nor <see cref="Guid.Empty"/>.
        /// </summary>
        /// <returns><see langword="true"/> if the value is not <see langword="null"/> and not empty.</returns>
        public bool IsNotEmpty() => !input.IsEmpty();

        /// <summary>
        /// Determines whether the value is neither <see langword="null"/> nor <see cref="Guid.Empty"/>.
        /// </summary>
        /// <returns><see langword="true"/> if the value is not <see langword="null"/> and not empty.</returns>
        public bool HasValue() => !input.IsEmpty();
    }

    extension(Guid? input)
    {
        /// <summary>
        /// Returns the value, or a new version 4 GUID when the value is <see langword="null"/> or empty.
        /// </summary>
        /// <returns>The original value or a new GUID.</returns>
        public Guid GetValueOrCreateNew() => input.IsEmpty() ? Guid.NewGuid() : input!.Value;

        /// <summary>
        /// Returns the value, or a new GUID of the requested version when the value is <see langword="null"/> or empty.
        /// </summary>
        /// <param name="guidVersion">The version of the GUID to create.</param>
        /// <returns>The original value or a new GUID.</returns>
        public Guid GetValueOrCreateNew(GuidVersion guidVersion) => input.IsEmpty() ? guidVersion switch
        {
            GuidVersion.Version7 => Guid.CreateVersion7(),
            _ => Guid.NewGuid()
        } : input!.Value;
    }
}