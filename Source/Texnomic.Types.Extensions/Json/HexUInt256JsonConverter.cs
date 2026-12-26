namespace Texnomic.Types.Extensions.Json;

/// <summary>
/// <see cref="JsonConverter{T}"/> that reads and writes <see cref="UInt256"/> values as
/// <c>0x</c>-prefixed lowercase hexadecimal strings with no leading zeros, the Ethereum JSON-RPC
/// <c>quantity</c> encoding. Zero is <c>0x0</c>.
/// </summary>
/// <remarks>
/// <para>
/// On read, the token must be a JSON string that starts with <c>0x</c> or <c>0X</c> and
/// carries up to 64 hex digits, with or without leading zeros and in either letter case. A
/// bare <c>0x</c> is read as zero. Anything else (a number, <c>null</c>, a missing prefix, a
/// character that is not a hex digit, more than 64 digits) throws <see cref="JsonException"/>,
/// with the cause as its inner exception.
/// </para>
/// <para>
/// Only values are supported. Using <see cref="UInt256"/> as a dictionary key is not, because
/// the key format (hexadecimal or decimal) differs between callers and has not been decided.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var Options = new JsonSerializerOptions
/// {
///     Converters = { new HexUInt256JsonConverter() },
/// };
///
/// UInt256 Value = JsonSerializer.Deserialize&lt;UInt256&gt;("\"0x1a\"", Options); // 26
/// string Json = JsonSerializer.Serialize(Value, Options);                        // "0x1a"
/// </code>
/// </example>
public sealed class HexUInt256JsonConverter : JsonConverter<UInt256>
{
    /// <inheritdoc />
    public override UInt256 Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            return reader.GetHexUInt256();
        }
        catch (Exception Error) when (Error is FormatException or ArgumentException or InvalidOperationException)
        {
            throw new JsonException($"The JSON Value Is Not A {nameof(UInt256)} Quantity: {Error.Message}", Error);
        }
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, UInt256 value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.ToString());
}
