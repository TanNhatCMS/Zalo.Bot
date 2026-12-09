namespace Zalo.Bot.Types;

/// <summary>One explicit rich-text style run of a sendMessage <c>text_styles</c> entry
/// (docs bot.zapps.me/docs/apis/sendMessage). Offsets are UTF-16 code units — the same unit
/// as .NET string indexing, so <c>text.IndexOf(...)</c>/<c>string.Length</c> values apply directly.</summary>
public class TextStyle
{
    /// <summary>Start offset of the styled range, in UTF-16 code units (0-based).
    /// Always serialized — offset 0 is valid and must not be dropped by WhenWritingDefault.</summary>
    [JsonPropertyName("start")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int Start { get; set; }

    /// <summary>Length of the styled range, in UTF-16 code units</summary>
    [JsonPropertyName("len")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public int Length { get; set; }

    /// <summary>Style codes applied to the range, e.g. ["b", "c_db342e"] — see <see cref="TextStyleCode"/>.
    /// Unknown codes are ignored by the platform; ranges outside the text are auto-adjusted or dropped.</summary>
    [JsonPropertyName("st")]
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)]
    public IReadOnlyList<string> Styles { get; set; } = [];

    /// <summary>Create a style run.</summary>
    /// <param name="start">Start offset in UTF-16 code units (0-based)</param>
    /// <param name="length">Length in UTF-16 code units</param>
    /// <param name="styles">Style codes, e.g. <c>[TextStyleCode.Bold, TextStyleCode.ColorRed]</c></param>
    public static TextStyle Of(int start, int length, params string[] styles) => new()
    {
        Start = start,
        Length = length,
        Styles = styles,
    };
}

/// <summary>Official style codes accepted in <see cref="TextStyle.Styles"/> (docs bot.zapps.me/docs/apis/sendMessage).</summary>
public static class TextStyleCode
{
    /// <summary>Bold text style (<c>"b"</c>).</summary>
    public const string Bold = "b";

    /// <summary>Italic text style (<c>"i"</c>).</summary>
    public const string Italic = "i";

    /// <summary>Underlined text style (<c>"u"</c>).</summary>
    public const string Underline = "u";

    /// <summary>Strikethrough text style (<c>"s"</c>).</summary>
    public const string Strikethrough = "s";

    /// <summary>Small font size (<c>"f_13"</c>).</summary>
    public const string FontSmall = "f_13";

    /// <summary>Normal font size (<c>"f_15"</c>).</summary>
    public const string FontNormal = "f_15";

    /// <summary>Large font size (<c>"f_18"</c>).</summary>
    public const string FontLarge = "f_18";

    /// <summary>Very large font size (<c>"f_20"</c>).</summary>
    public const string FontVeryLarge = "f_20";

    /// <summary>Default text color (<c>"c_050a19"</c>).</summary>
    public const string ColorDefault = "c_050a19";

    /// <summary>Green text color (<c>"c_15a85f"</c>).</summary>
    public const string ColorGreen = "c_15a85f";

    /// <summary>Yellow text color (<c>"c_f7b503"</c>).</summary>
    public const string ColorYellow = "c_f7b503";

    /// <summary>Orange text color (<c>"c_f27806"</c>).</summary>
    public const string ColorOrange = "c_f27806";

    /// <summary>Red text color (<c>"c_db342e"</c>).</summary>
    public const string ColorRed = "c_db342e";

    /// <summary>Unordered list marker (<c>"lst_1"</c>).</summary>
    public const string ListUnordered = "lst_1";

    /// <summary>Ordered list marker (<c>"lst_2"</c>).</summary>
    public const string ListOrdered = "lst_2";

    /// <summary>Indentation level 1 (<c>"ind_1"</c>).</summary>
    public const string Indent1 = "ind_1";

    /// <summary>Indentation level 2 (<c>"ind_2"</c>).</summary>
    public const string Indent2 = "ind_2";

    /// <summary>Indentation level 3 (<c>"ind_3"</c>).</summary>
    public const string Indent3 = "ind_3";

    /// <summary>Indentation level 4 (<c>"ind_4"</c>).</summary>
    public const string Indent4 = "ind_4";

    /// <summary>Indentation level 5 (<c>"ind_5"</c>).</summary>
    public const string Indent5 = "ind_5";
}
