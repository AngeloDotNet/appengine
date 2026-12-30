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
            });

            // Dopo ogni Configure: il modifier avvolge la catena finale, compresi i context aggiunti dall'applicazione
            services.PostConfigure<Microsoft.AspNetCore.Http.Json.JsonOptions>(options =>
                options.SerializerOptions.TypeInfoResolver = options.SerializerOptions.TypeInfoResolver?.WithAddedModifier(OmitStructsWithoutValue));

            return services;
        }
    }

    // JsonElement, ImmutableArray e ArraySegment non assegnati non sono null, ma scriverli lancia un'eccezione: si omettono
    private static void OmitStructsWithoutValue(JsonTypeInfo typeInfo)
    {
        foreach (var property in typeInfo.Properties)
        {
            var type = property.PropertyType;

            var definition = type.IsGenericType ? type.GetGenericTypeDefinition() : null;

            if (type != typeof(JsonElement) && definition != typeof(ImmutableArray<>) && definition != typeof(ArraySegment<>))
            {
                continue;
            }

            var unset = Activator.CreateInstance(type)!;
            var shouldSerialize = property.ShouldSerialize;

            property.ShouldSerialize = (owner, value) => !unset.Equals(value) && (shouldSerialize?.Invoke(owner, value) ?? true);
        }
    }
}
