using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppEngine.Serialization;

/// <summary>
/// JSON converter that reads a <see cref="DateTime"/> as UTC and writes it in a UTC format.
/// </summary>
public class UtcDateTimeConverter(string? serializationFormat) : JsonConverter<DateTime>
{
    private readonly string serializationFormat = serializationFormat ?? "yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'fffffff'Z'";

    /// <summary>
    /// Initializes a new instance that uses the ISO 8601 UTC format with seven fractional digits.
    /// </summary>
    public UtcDateTimeConverter() : this(null)
    { }

    /// <inheritdoc />
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.GetDateTime().ToUniversalTime();

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue((value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value).ToString(serializationFormat, CultureInfo.InvariantCulture));
}