using System.Text.Json.Serialization;

namespace Texnomic.Types.Extensions.Json;

/// <summary>
/// <see cref="JsonConverter{T}"/> that reads and writes <see cref="byte"/> arrays as
/// <c>0x</c>-prefixed lowercase hexadecimal strings — the canonical Ethereum JSON-RPC
/// <c>data</c> encoding.
/// </summary>
/// <remarks>
/// <para>
/// On read, the converter accepts any <c>0x</c>-prefixed hex string. Odd-length payloads are
/// left-padded with a leading zero nibble before decoding.
/// </para>
/// <para>
/// On write, the buffer is emitted as a single <c>0x</c>-prefixed lowercase hexadecimal
/// string. An empty buffer produces <c>"0x"</c>.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var Options = new JsonSerializerOptions
/// {
///     Converters = { new HexByteArrayJsonConverter() },
/// };
///
/// byte[] Bytes = JsonSerializer.Deserialize&lt;byte[]&gt;("\"0xdeadbeef\"", Options);
/// string Json  = JsonSerializer.Serialize(Bytes, Options); // "0xdeadbeef"
/// </code>
/// </example>
public sealed class HexByteArrayJsonConverter : JsonConverter<byte[]>
{
    /// <inheritdoc />
    public override byte[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        try
        {
            return reader.GetHexBytes();
        }
        catch (Exception Error) when (Error is FormatException or ArgumentException or IndexOutOfRangeException)
        {
            throw new JsonException($"The JSON Value Is Not A Hexadecimal Byte String: {Error.Message}", Error);
        }
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, byte[] value, JsonSerializerOptions options)
        => writer.WriteStringValue(value.AsHex(Prefixed: true));
}
