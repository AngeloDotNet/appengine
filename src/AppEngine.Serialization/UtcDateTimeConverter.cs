namespace AppEngine.Serialization;

/// <summary>
/// JSON converter that reads a <see cref="DateTime"/> as UTC and writes it in a UTC format.
/// A value without offset is read as UTC.
/// </summary>
public sealed class UtcDateTimeConverter(string? serializationFormat) : JsonConverter<DateTime>
{
    private readonly string serializationFormat = serializationFormat ?? "yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'fffffff'Z'";

    /// <summary>
    /// Initializes a new instance that uses the ISO 8601 UTC format with seven fractional digits.
    /// </summary>
    public UtcDateTimeConverter() : this(null)
    { }

    /// <inheritdoc />
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetDateTime();

        // Senza offset il valore è già UTC, come in scrittura: convertirlo dipenderebbe dal fuso del server
        return value.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(value, DateTimeKind.Utc) : value.ToUniversalTime();
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue((value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value).ToString(serializationFormat, CultureInfo.InvariantCulture));
}