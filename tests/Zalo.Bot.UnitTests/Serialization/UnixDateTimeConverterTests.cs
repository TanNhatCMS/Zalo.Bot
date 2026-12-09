using System.Globalization;
using System.Text;
using Zalo.Bot.Serialization;

namespace Zalo.Bot.UnitTests.Serialization;

public class UnixDateTimeConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new UnixDateTimeConverter() },
    };

    [Fact]
    public void Deserialize_ReadsUnixSecondsAsUtc()
    {
        DateTime value = JsonSerializer.Deserialize<DateTime>("1700000000", Options);

        Assert.Equal(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc), value);
    }

    [Fact]
    public void Serialize_WritesUnixSeconds()
    {
        string json = JsonSerializer.Serialize(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc), Options);

        Assert.Equal("1700000000", json);
    }

    [Fact]
    public void RoundTrips_InsideAnObject()
    {
        Holder original = new() { At = new DateTime(2026, 10, 30, 8, 30, 0, DateTimeKind.Utc) };

        string json = JsonSerializer.Serialize(original, Options);
        Holder? back = JsonSerializer.Deserialize<Holder>(json, Options);

        Assert.NotNull(back);
        Assert.Equal(original.At, back.At);
    }

    [Fact]
    public void Deserialize_RejectsNegativeSeconds()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DateTime>("-5", Options));
    }

    [Fact]
    public void Read_ConvertsUnixSecondsToUtc()
    {
        DateTime value = ReadSeconds(1_700_000_000);

        Assert.Equal(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc), value);
        Assert.Equal(DateTimeKind.Utc, value.Kind);
    }

    [Fact]
    public void Read_TreatsZeroAsDefault()
    {
        Assert.Equal(default, ReadSeconds(0));
    }

    [Fact]
    public void Read_RejectsDatesBeforeTheEpoch()
    {
        Assert.Throws<JsonException>(() => ReadSeconds(-1));
    }

    [Fact]
    public void Write_ConvertsUtcToUnixSeconds()
    {
        Assert.Equal("1700000000", Write(new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc)));
    }

    [Fact]
    public void Write_ConvertsLocalTimeThroughUtc()
    {
        DateTime local = new DateTime(2023, 11, 14, 22, 13, 20, DateTimeKind.Utc).ToLocalTime();

        Assert.Equal("1700000000", Write(local));
    }

    [Fact]
    public void Write_WritesZeroForDefault()
    {
        Assert.Equal("0", Write(default));
    }

    [Fact]
    public void Write_RejectsDatesBeforeTheEpoch()
    {
        Assert.Throws<JsonException>(() => Write(new DateTime(1960, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
    }

    [Fact]
    public void RoundTrips_Util()
    {
        DateTime original = new(2026, 10, 30, 8, 30, 0, DateTimeKind.Utc);

        Assert.Equal(original, ReadSeconds(long.Parse(Write(original), CultureInfo.InvariantCulture)));
    }

    private static DateTime ReadSeconds(long seconds)
    {
        Utf8JsonReader reader = new(Encoding.UTF8.GetBytes(seconds.ToString(CultureInfo.InvariantCulture)));
        reader.Read();
        return UnixDateTimeConverterUtil.Read(ref reader, typeof(DateTime));
    }

    private static string Write(DateTime value)
    {
        using MemoryStream stream = new();
        using (Utf8JsonWriter writer = new(stream))
            UnixDateTimeConverterUtil.Write(writer, value);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private sealed class Holder
    {
        public DateTime At { get; set; }
    }
}
