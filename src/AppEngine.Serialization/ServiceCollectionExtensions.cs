namespace AppEngine.Serialization;

/// <summary>
/// Provides extension methods to configure the HTTP JSON options.
/// </summary>
public static class ServiceCollectionExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Configures HTTP JSON options to omit null values during serialization, convert enums to strings, and use
        /// UTC date time format.
        /// </summary>
        /// <returns>The service collection.</returns>
        public IServiceCollection AddHttpJsonOptions()
        {
            services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;

                options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
                options.SerializerOptions.Converters.Add(new UtcDateTimeConverter());

                options.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;

                options.SerializerOptions.TypeInfoResolver = options.SerializerOptions.TypeInfoResolver?.WithAddedModifier(OmitStructsWithoutValue);
            });

            return services;
        }
    }

    // JsonElement e ImmutableArray non assegnati non sono null, ma scriverli lancia un'eccezione: si omettono
    private static void OmitStructsWithoutValue(JsonTypeInfo typeInfo)
    {
        foreach (var property in typeInfo.Properties)
        {
            var type = property.PropertyType;

            if (type != typeof(JsonElement) && !(type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ImmutableArray<>)))
            {
                continue;
            }

            var unset = Activator.CreateInstance(type)!;
            var shouldSerialize = property.ShouldSerialize;

            property.ShouldSerialize = (owner, value) => !unset.Equals(value) && (shouldSerialize?.Invoke(owner, value) ?? true);
        }
    }
}
