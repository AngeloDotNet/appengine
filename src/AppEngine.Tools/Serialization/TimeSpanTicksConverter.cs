using System.Text.Json;
using System.Text.Json.Serialization;

namespace AppEngine.Tools.Serialization;

/// <summary>
/// JSON converter that reads and writes a <see cref="TimeSpan"/> as a number of ticks.
/// </summary>
public class TimeSpanTicksConverter : JsonConverter<TimeSpan>
{
    /// <inheritdoc />
    public override TimeSpan Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => TimeSpan.FromTicks(reader.GetInt64());

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, TimeSpan value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value.Ticks);
}