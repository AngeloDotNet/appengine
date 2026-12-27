using System.Collections.Concurrent;
using System.Globalization;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Resources;

namespace AppEngine.Extensions;

/// <summary>
/// Provides extension methods for enumerations.
/// </summary>
public static class EnumExtensions
{
    // Un ResourceManager per tipo di risorsa: crearlo a ogni lettura è costoso e azzera la sua cache interna.
    private static readonly ConcurrentDictionary<Type, ResourceManager> resourceManagers = new();

    extension(Enum @enum)
    {
        /// <summary>
        /// Gets the description of the value, read from the name of <see cref="DisplayAttribute"/>, resolved from its resource type when one is set.
        /// Flag combinations are returned as a comma separated list.
        /// </summary>
        /// <returns>The description, or the member name when no description is defined.</returns>
        public string GetDescription()
        {
            ArgumentNullException.ThrowIfNull(@enum);

            var descriptions = new List<string?>();
            var type = @enum.GetType();

            foreach (var item in @enum.GetFlags())
            {
                var enumDescription = item.ToString();
                var fieldInfo = type.GetRuntimeField(enumDescription)!;

                enumDescription = GetFieldInfoDescription(fieldInfo, defaultValue: enumDescription);

                descriptions.Add(enumDescription);
            }

            if (descriptions.Count != 0)
            {
                return string.Join(", ", descriptions);
            }

            return @enum.ToString();
        }
    }

    extension<T>(T @enum) where T : Enum
    {
        /// <summary>
        /// Gets the individual flags that are set in the value.
        /// </summary>
        /// <returns>The set flags; for a zero value, the zero member if defined. Empty when the value has bits that no member covers.</returns>
        public IEnumerable<T> GetFlags()
        {
            ArgumentNullException.ThrowIfNull(@enum);

            var values = Enum.GetValues(@enum.GetType()).Cast<T>().ToArray();
            var value = Convert.ToInt64(@enum, CultureInfo.InvariantCulture);
            var bits = value;
            var results = new List<T>();

            for (var i = values.Length - 1; i >= 0; i--)
            {
                var mask = Convert.ToInt64(values[i], CultureInfo.InvariantCulture);

                if (i == 0 && mask == 0L)
                {
                    break;
                }

                if ((bits & mask) == mask)
                {
                    results.Add(values[i]);
                    bits -= mask;
                }
            }

            if (bits != 0L)
            {
                return [];
            }

            if (value != 0L)
            {
                results.Reverse();
                return results;
            }

            return values.Length > 0 && Convert.ToInt64(values[0], CultureInfo.InvariantCulture) == 0L ? [values[0]] : [];
        }
    }

    /// <summary>
    /// Gets the numeric values and descriptions of an enumeration type.
    /// </summary>
    /// <returns>A dictionary that maps each value to its description.</returns>
    public static Dictionary<int, string?> GetDescriptions<T>() where T : Enum => GetDescriptions(typeof(T));

    extension(Type enumType)
    {
        /// <summary>
        /// Gets the numeric values and descriptions of the enumeration type.
        /// </summary>
        /// <returns>A dictionary that maps each value to its description. Members that share a value keep the description of the first one.</returns>
        /// <exception cref="OverflowException">A value of the enumeration does not fit in an <see cref="int"/>.</exception>
        public Dictionary<int, string?> GetDescriptions()
        {
            ArgumentNullException.ThrowIfNull(enumType);

            var descriptions = new Dictionary<int, string?>();
            var fields = enumType.GetRuntimeFields().Where(f => f.IsStatic).ToList();

            foreach (var fieldInfo in fields)
            {
                var value = Convert.ToInt32(fieldInfo.GetValue(null), CultureInfo.InvariantCulture);

                if (!descriptions.ContainsKey(value))
                {
                    descriptions.Add(value, GetFieldInfoDescription(fieldInfo, defaultValue: fieldInfo.Name));
                }
            }

            return descriptions;
        }
    }

    private static string? GetFieldInfoDescription(FieldInfo fieldInfo, string? defaultValue)
    {
        string? enumDescription;

        var displayAttribute = fieldInfo.GetCustomAttribute<DisplayAttribute>();

        if (displayAttribute?.ResourceType is null)
        {
            enumDescription = displayAttribute?.Name;
        }
        else
        {
            var resourceManager = resourceManagers.GetOrAdd(displayAttribute.ResourceType, static type => new ResourceManager(type));
            enumDescription = resourceManager.GetString(displayAttribute.Name!, CultureInfo.CurrentUICulture) ?? displayAttribute.Name;
        }

        return enumDescription ?? defaultValue;
    }
}