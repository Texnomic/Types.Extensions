namespace Texnomic.Types.Extensions.Json;

/// <summary>
/// <see cref="JsonConverter{T}"/> that reads and writes <see cref="Int256"/> values as a JSON
/// string holding a decimal integer, with a leading <c>-</c> when negative: <c>"-5"</c>.
/// </summary>
/// <remarks>
/// <para>
/// The value is a string and not a JSON number, because most JSON parsers hold numbers as
/// 64-bit floating point and would lose every digit past the sixteenth.
/// </para>
/// <para>
/// On read, the token must be a JSON string of ASCII digits with an optional leading
/// <c>-</c>. Anything else (a JSON number, <c>null</c>, a <c>+</c> sign, white space, a
/// digit separator, a <c>0x</c> word, an empty string, a value outside -2^255 to 2^255 - 1)
/// throws <see cref="JsonException"/>. On write, the text has no leading zeros and is the
/// same on every machine.
/// </para>
/// <para>
/// Only values are supported, not dictionary keys.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var Options = new JsonSerializerOptions
/// {
///     Converters = { new DecimalInt256JsonConverter() },
/// };
///
/// Int256 Value = JsonSerializer.Deserialize&lt;Int256&gt;("\"-5\"", Options); // -5
/// string Json = JsonSerializer.Serialize(Value, Options);                  // "-5"
/// </code>
/// </example>
public sealed class DecimalInt256JsonConverter : JsonConverter<Int256>
{
    /// <inheritdoc />
    public override Int256 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is not JsonTokenType.String)
            throw new JsonException($"The JSON Value Is Not A Decimal {nameof(Int256)}: It Is Read From A String Token, Not From {reader.TokenType}.");

        var Text = reader.GetString();

        if (IsDecimal(Text) is false)
            throw new JsonException($"The JSON Value Is Not A Decimal {nameof(Int256)}: Only Digits With An Optional Leading Minus Are Accepted.");

        if (Int256.TryParse(Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var Value) is false)
            throw new JsonException($"The JSON Value Is Not A Decimal {nameof(Int256)}: It Does Not Fit.");

        return Value;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, Int256 value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString("D", CultureInfo.InvariantCulture));

    /// <summary>Whether the text is one or more ASCII digits with an optional leading minus.</summary>
    private static bool IsDecimal(ReadOnlySpan<char> Text)
    {
        if (Text.StartsWith('-'))
            Text = Text[1..];

        return Text.IsEmpty is false && Text.ContainsAnyExceptInRange('0', '9') is false;
    }
}
