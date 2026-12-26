using System.Text.Json.Serialization;

namespace Texnomic.Types.Extensions.Json;

/// <summary>
/// <see cref="JsonConverter{T}"/> that reads and writes <see cref="BigInteger"/> values as
/// <c>0x</c>-prefixed lowercase hexadecimal strings — the canonical Ethereum JSON-RPC
/// <c>quantity</c> encoding.
/// </summary>
/// <remarks>
/// <para>
/// On read, the converter accepts any <c>0x</c>-prefixed hex string (odd-length payloads are
/// left-padded with a leading zero nibble) and decodes it as an unsigned integer of any length.
/// </para>
/// <para>
/// On write, the value is rendered with the shortest hex payload possible
/// (<c>0x0</c> for zero, no other leading zeros), matching the
/// <see href="https://ethereum.org/en/developers/docs/apis/json-rpc/#hex-encoding">Ethereum JSON-RPC hex-encoding rules</see>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var Options = new JsonSerializerOptions
/// {
///     Converters = { new HexBigIntegerJsonConverter() },
/// };
///
/// BigInteger Value = JsonSerializer.Deserialize&lt;BigInteger&gt;("\"0x1a\"", Options); // 26
/// string Json = JsonSerializer.Serialize(Value, Options);                              // "0x1a"
/// </code>
/// </example>
public sealed class HexBigIntegerJsonConverter : JsonConverter<BigInteger>
{
    /// <inheritdoc />
    public override BigInteger Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            return reader.GetHexBytes().ToBigInteger();
        }
        catch (Exception Error) when (Error is FormatException or ArgumentException or IndexOutOfRangeException)
        {
            throw new JsonException($"The JSON Value Is Not A Hexadecimal Quantity: {Error.Message}", Error);
        }
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, BigInteger value, JsonSerializerOptions options)
    {
        var Hex = value.AsHex(Prefixed: false);

        writer.WriteStringValue(Hex.Length == 0 ? "0x0" : $"0x{Hex}");
    }
}
