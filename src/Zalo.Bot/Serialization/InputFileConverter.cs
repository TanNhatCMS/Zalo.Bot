namespace Zalo.Bot.Serialization;

/// <summary>JSON converter for <see cref="InputFile"/> (<see cref="InputFileUrl"/> and <see cref="InputFileId"/>).</summary>
public sealed class InputFileConverter : JsonConverter<InputFile?>
{
    /// <inheritdoc/>
    public override bool CanConvert(Type typeToConvert) => typeof(InputFile).IsAssignableFrom(typeToConvert);

    /// <inheritdoc/>
    public override InputFile? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return null;

        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Could not read JSON value for InputFile.");

        var value = reader.GetString();
        return value is null ? null : InputFile.FromString(value);
    }

    /// <inheritdoc/>
    public override void Write(Utf8JsonWriter writer, InputFile? value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        switch (value)
        {
            case InputFileId file:
                writer.WriteStringValue(file.Id);
                break;
            case InputFileUrl file:
                writer.WriteStringValue(file.Url.ToString());
                break;
            case InputFileStream:
                throw new NotSupportedException("InputFileStream cannot be serialized to JSON; upload it via multipart/form-data.");
            case null:
                writer.WriteNullValue();
                break;
            default:
                throw new JsonException("File Type not supported");
        }
    }
}
