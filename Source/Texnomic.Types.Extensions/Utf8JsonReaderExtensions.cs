namespace Texnomic.Types.Extensions;

/// <summary>
/// Extensions for <see cref="Utf8JsonReader"/> that read <c>0x</c>-prefixed hexadecimal string
/// tokens directly into numeric types, plus a pooled <see cref="string"/> reader that avoids
/// repeated allocations for recurring values.
/// </summary>
public static class Utf8JsonReaderExtensions
{
    extension(Utf8JsonReader Reader)
    {
        /// <summary>Reads the current token as a hex string and returns a <see cref="BigDecimal"/>.</summary>
        public BigDecimal GetHexBigDecimal() => Reader.GetHexBytes().ToBigInteger().ToBigDecimal();

        /// <summary>Reads the current token as a hex string and scales it by <paramref name="Denominator"/>.</summary>
        /// <param name="Denominator">The denominator applied during conversion.</param>
        public BigDecimal GetHexBigDecimal(BigInteger Denominator) => Reader.GetHexBytes().ToBigInteger().ToBigDecimal(Denominator);

        /// <summary>Reads the current token, a <c>0x</c>-prefixed hex string, as an unsigned 256-bit word.</summary>
        /// <exception cref="ArgumentException">There are more than 64 hexadecimal digits.</exception>
        /// <exception cref="FormatException">A character after the prefix is not a hexadecimal digit.</exception>
        public UInt256 GetHexUInt256() => Reader.GetStringOptimized().HexToUInt256();

        /// <summary>Reads the current token as a signed 256-bit integer.</summary>
        public BigInteger GetHexInt256() => Reader.GetHexBytes().ToInt256();

        /// <summary>Reads the current token as an unsigned 64-bit integer.</summary>
        public ulong GetHexUInt64() => Reader.GetHexBytes().ToUInt64();

        /// <summary>Reads the current token as a signed 64-bit integer.</summary>
        public long GetHexInt64() => Reader.GetHexBytes().ToInt64();

        /// <summary>Reads the current token as an unsigned 32-bit integer.</summary>
        public uint GetHexUInt32() => Reader.GetHexBytes().ToUInt32();

        /// <summary>Reads the current token as a signed 32-bit integer.</summary>
        public int GetHexInt32() => Reader.GetHexBytes().ToInt32();

        /// <summary>
        /// Reads the current token as a <c>0x</c>-prefixed hex string and decodes it to a byte array.
        /// </summary>
        public byte[] GetHexBytes() => Reader.GetStringOptimized().HexToBytes();

        /// <summary>
        /// Reads the current token's value as a <see cref="string"/>, interning it through
        /// <see cref="StringPool.Shared"/> so that repeated values share a single allocation.
        /// </summary>
        public string GetStringOptimized() => StringPool.Shared.GetOrAdd(Reader.ValueSpan, Encoding.UTF8);
    }
}
