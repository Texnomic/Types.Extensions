namespace Texnomic.Types.Extensions.Json;

/// <summary>
/// <see cref="JsonConverter{T}"/> that reads and writes <see cref="Int256"/> values as a
/// <c>0x</c>-prefixed two's complement word, the form an ABI-encoded <c>int256</c> has in
/// hexadecimal: -1 is <c>0x</c> followed by 64 <c>f</c> digits.
/// </summary>
/// <remarks>
/// <para>
/// On write, the value is always the full word: <c>0x</c> and exactly 64 lowercase digits. A
/// shorter form cannot be told apart from a positive number, so none is written.
/// </para>
/// <para>
/// On read, the rules are those of <see cref="HexUInt256JsonConverter"/>: the token must be a
/// JSON string that starts with <c>0x</c> or <c>0X</c> and carries up to 64 hex digits in
/// either letter case. Fewer than 64 digits are zero-extended, so <c>0xff</c> is 255, and a
/// bare <c>0x</c> is zero. Anything else (a number, <c>null</c>, a missing prefix, a minus
/// sign, a character that is not a hex digit, more than 64 digits) throws
/// <see cref="JsonException"/>, with the cause as its inner exception.
/// </para>
/// <para>
/// An <see cref="Int256"/> dictionary key follows the same rule and has the same written form
/// as a value: the full word, <c>0x</c> and 64 digits.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var Options = new JsonSerializerOptions
/// {
///     Converters = { new HexInt256JsonConverter() },
/// };
///
/// Int256 Value = JsonSerializer.Deserialize&lt;Int256&gt;($"\"0x{new string('f', 64)}\"", Options); // -1
/// string Json = JsonSerializer.Serialize(Value, Options);                                        // "0xffff...ffff"
/// </code>
/// </example>
public sealed class HexInt256JsonConverter : JsonConverter<Int256>
{
    /// <inheritdoc />
    public override Int256 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.GetHexUInt256().AsSigned();

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, Int256 value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.AsHex());

    /// <inheritdoc />
    public override Int256 ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        => reader.GetHexUInt256().AsSigned();

    /// <inheritdoc />
    public override void WriteAsPropertyName(Utf8JsonWriter writer, Int256 value, JsonSerializerOptions options)
        => writer.WritePropertyName(value.AsHex());
}
