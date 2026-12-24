using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppEngine.Tools.Serialization;

/// <summary>
/// JSON converter that trims leading and trailing white space from strings when reading and writing.
/// </summary>
public class StringTrimmingConverter : JsonConverter<string>
{
    /// <inheritdoc />
    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.GetString()?.Trim();

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, string value, JsonSerializerOptions options)
        => writer.WriteStringValue(value?.Trim());
}