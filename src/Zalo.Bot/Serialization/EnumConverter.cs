namespace Zalo.Bot.Serialization;

/// <summary>JSON converter that serializes enum values using <see cref="JsonNamingPolicy.SnakeCaseLower"/>.</summary>
/// <typeparam name="TEnum">The enum type to convert.</typeparam>
public class EnumConverter<TEnum> : JsonConverter<TEnum> where TEnum : struct, Enum
{
    private static readonly Dictionary<string, TEnum> s_mapRead = new(StringComparer.Ordinal);
    private static readonly Dictionary<TEnum, string> s_mapWrite = [];

    static EnumConverter()
    {
        var names = Enum.GetNames<TEnum>();
        var values = Enum.GetValues<TEnum>();
        for (int i = 0; i < names.Length; i++)
        {
            var snakeName = JsonNamingPolicy.SnakeCaseLower.ConvertName(names[i]);
            s_mapRead[snakeName] = values[i];
            s_mapWrite[values[i]] = snakeName;
        }
    }

    /// <inheritdoc/>
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var str = reader.GetString();
        if (str is null) return default;
        s_mapRead.TryGetValue(str, out var value);
        return value;
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        if (!s_mapWrite.TryGetValue(value, out var str))
            throw new JsonException($"Can't serialize value {value} for enum {typeof(TEnum).Name}");
        writer.WriteStringValue(str);
    }
}
