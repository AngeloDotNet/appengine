namespace AppEngine.Serialization.Tests;

public class JsonConvertersTests
{
    private static JsonSerializerOptions Options(params System.Text.Json.Serialization.JsonConverter[] converters)
    {
        var options = new JsonSerializerOptions();
        foreach (var converter in converters)
        {
            options.Converters.Add(converter);
        }

        return options;
    }

    // ShortDateConverter

    [Fact]
    public void ShortDate_Write_UsesDateOnlyFormat()
    {
        var json = JsonSerializer.Serialize(new DateTime(2025, 3, 4, 15, 30, 0), Options(new ShortDateConverter()));

        Assert.Equal("\"2025-03-04\"", json);
    }

    [Fact]
    public void ShortDate_Write_CustomFormat()
    {
        var json = JsonSerializer.Serialize(new DateTime(2025, 3, 4), Options(new ShortDateConverter("yyyy/MM/dd")));

        Assert.Equal("\"2025/03/04\"", json);
    }

    [Theory]
    [InlineData("\"2025-03-04\"")]
    [InlineData("\"2025-03-04T10:15:00Z\"")]
    public void ShortDate_Read_ReturnsDatePart(string json)
    {
        var value = JsonSerializer.Deserialize<DateTime>(json, Options(new ShortDateConverter()));

        Assert.Equal(new DateTime(2025, 3, 4), value);
    }

    [Theory]
    [InlineData("\"not-a-date\"")]
    [InlineData("null")]
    [InlineData("\"' OR 1=1 --\"")]
    public void ShortDate_Read_InvalidInput_Throws(string json) =>
        Assert.ThrowsAny<Exception>(() => JsonSerializer.Deserialize<DateTime>(json, Options(new ShortDateConverter())));

    // StringTrimmingConverter

    [Fact]
    public void StringTrimming_Read_TrimsValue()
    {
        var value = JsonSerializer.Deserialize<string>("\"  hello world \\t\"", Options(new StringTrimmingConverter()));

        Assert.Equal("hello world", value);
    }

    [Fact]
    public void StringTrimming_Read_Null_ReturnsNull() =>
        Assert.Null(JsonSerializer.Deserialize<string>("null", Options(new StringTrimmingConverter())));

    [Fact]
    public void StringTrimming_Write_TrimsValue()
    {
        var json = JsonSerializer.Serialize("  hello ", Options(new StringTrimmingConverter()));

        Assert.Equal("\"hello\"", json);
    }

    [Fact]
    public void StringTrimming_Read_DoesNotAlterInnerContent()
    {
        var value = JsonSerializer.Deserialize<string>("\" <b>a  b</b> \"", Options(new StringTrimmingConverter()));

        Assert.Equal("<b>a  b</b>", value);
    }

    // TimeSpanTicksConverter

    [Fact]
    public void TimeSpanTicks_RoundTrips()
    {
        var options = Options(new TimeSpanTicksConverter());
        var value = TimeSpan.FromMinutes(90);

        var json = JsonSerializer.Serialize(value, options);

        Assert.Equal(value.Ticks.ToString(), json);
        Assert.Equal(value, JsonSerializer.Deserialize<TimeSpan>(json, options));
    }

    [Fact]
    public void TimeSpanTicks_Read_NonNumber_Throws() =>
        Assert.ThrowsAny<Exception>(() => JsonSerializer.Deserialize<TimeSpan>("\"01:00:00\"", Options(new TimeSpanTicksConverter())));

    // UtcDateTimeConverter

    [Fact]
    public void UtcDateTime_Write_Utc_UsesIsoFormatWithZ()
    {
        var json = JsonSerializer.Serialize(new DateTime(2025, 3, 4, 10, 0, 0, DateTimeKind.Utc), Options(new UtcDateTimeConverter()));

        Assert.Equal("\"2025-03-04T10:00:00.0000000Z\"", json);
    }

    [Fact]
    public void UtcDateTime_Write_Local_IsConvertedToUtc()
    {
        var local = new DateTime(2025, 3, 4, 10, 0, 0, DateTimeKind.Local);

        var json = JsonSerializer.Serialize(local, Options(new UtcDateTimeConverter()));

        var expected = local.ToUniversalTime().ToString("yyyy'-'MM'-'dd'T'HH':'mm':'ss'.'fffffff'Z'");
        Assert.Equal($"\"{expected}\"", json);
    }

    [Fact]
    public void Current_UtcDateTime_Write_Unspecified_IsLabelledUtcWithoutConversion()
    {
        // Documents current behavior: an Unspecified DateTime is written as-is with a "Z" suffix.
        var json = JsonSerializer.Serialize(new DateTime(2025, 3, 4, 10, 0, 0, DateTimeKind.Unspecified), Options(new UtcDateTimeConverter()));

        Assert.Equal("\"2025-03-04T10:00:00.0000000Z\"", json);
    }

    [Fact]
    public void UtcDateTime_Read_Offset_IsConvertedToUtc()
    {
        var value = JsonSerializer.Deserialize<DateTime>("\"2025-03-04T10:00:00+01:00\"", Options(new UtcDateTimeConverter()));

        Assert.Equal(new DateTime(2025, 3, 4, 9, 0, 0, DateTimeKind.Utc), value);
        Assert.Equal(DateTimeKind.Utc, value.Kind);
    }

    // Su un server in UTC passerebbe anche leggendo l'ora locale: il difetto si vede con un fuso diverso
    [Theory]
    [InlineData("\"2025-03-04T10:00:00\"", 10)]
    [InlineData("\"2025-03-04\"", 0)]
    public void UtcDateTime_Read_WithoutOffset_IsUtc(string json, int hour)
    {
        var value = JsonSerializer.Deserialize<DateTime>(json, Options(new UtcDateTimeConverter()));

        Assert.Equal(new DateTime(2025, 3, 4, hour, 0, 0, DateTimeKind.Utc), value);
        Assert.Equal(DateTimeKind.Utc, value.Kind);
    }

    [Fact]
    public void UtcDateTime_Write_CustomFormat()
    {
        var json = JsonSerializer.Serialize(new DateTime(2025, 3, 4, 10, 0, 0, DateTimeKind.Utc), Options(new UtcDateTimeConverter("yyyy-MM-dd HH:mm")));

        Assert.Equal("\"2025-03-04 10:00\"", json);
    }

    // Input malformato o fuori limite: rifiuto controllato (JsonException, quindi 400 e non 500)

    [Theory]
    [InlineData("\"not-a-date\"")]
    [InlineData("123")]
    [InlineData("{}")]
    public void ShortDate_Read_Malformed_ThrowsJsonException(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DateTime>(json, Options(new ShortDateConverter())));

    [Theory]
    [InlineData("\"not-a-date\"")]
    [InlineData("123")]
    public void UtcDateTime_Read_Malformed_ThrowsJsonException(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DateTime>(json, Options(new UtcDateTimeConverter())));

    [Theory]
    [InlineData("\"abc\"")]
    [InlineData("1.5")]
    [InlineData("99999999999999999999")]
    public void TimeSpanTicks_Read_Malformed_ThrowsJsonException(string json) =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<TimeSpan>(json, Options(new TimeSpanTicksConverter())));

    [Fact]
    public void StringTrimming_Read_NotAString_ThrowsJsonException() =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<string>("123", Options(new StringTrimmingConverter())));

    [Fact]
    public void ShortDate_Read_OversizedInput_ThrowsJsonExceptionWithoutEchoingIt()
    {
        var json = "\"" + new string('9', 100_000) + "\"";

        var exception = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DateTime>(json, Options(new ShortDateConverter())));

        Assert.True(exception.Message.Length < 1_000);
    }

    [Fact]
    public void StringTrimming_Read_OversizedInput_IsTrimmed()
    {
        var json = "\"  " + new string('a', 1_000_000) + "  \"";

        var value = JsonSerializer.Deserialize<string>(json, Options(new StringTrimmingConverter()));

        Assert.Equal(1_000_000, value!.Length);
    }

    // Cultura della richiesta

    [Theory]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    public void DateConverters_Write_IgnoreTheCurrentCulture(string culture)
    {
        var date = new DateTime(2026, 3, 4, 15, 30, 0, DateTimeKind.Utc);
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.Equal("\"2026-03-04\"", JsonSerializer.Serialize(date, Options(new ShortDateConverter())));
            Assert.Equal("\"2026-03-04T15:30:00.0000000Z\"", JsonSerializer.Serialize(date, Options(new UtcDateTimeConverter())));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
