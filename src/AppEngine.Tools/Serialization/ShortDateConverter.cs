using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppEngine.Tools.Serialization;

/// <summary>
/// JSON converter that reads and writes a <see cref="DateTime"/> as a short date.
/// </summary>
public class ShortDateConverter(string? serializationFormat) : JsonConverter<DateTime>
{
    private readonly string serializationFormat = serializationFormat ?? "yyyy-MM-dd";

    /// <summary>
    /// Initializes a new instance that uses the <c>yyyy-MM-dd</c> format.
    /// </summary>
    public ShortDateConverter() : this(null)
    { }

    /// <inheritdoc />
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        return DateTimeOffset.Parse(value!, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal).Date;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString(serializationFormat));
}