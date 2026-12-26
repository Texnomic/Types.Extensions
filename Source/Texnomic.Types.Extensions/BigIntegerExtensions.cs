namespace Texnomic.Types.Extensions;

/// <summary>
/// Extension methods for <see cref="BigInteger"/> values.
/// </summary>
public static class BigIntegerExtensions
{
    extension(BigInteger Value)
    {
        /// <summary>Converts the value to a <see cref="BigDecimal"/> with an implicit denominator of one.</summary>
        public BigDecimal ToBigDecimal() => new(Value);

        /// <summary>Converts the value to a <see cref="BigDecimal"/> scaled by <paramref name="Denominator"/>.</summary>
        public BigDecimal ToBigDecimal(BigInteger Denominator) => new(Value, Denominator);

        /// <summary>Encodes the value into its minimal unsigned byte representation.</summary>
        public byte[] ToBytes(bool IsBigEndian = true)
            => Value.ToByteArray(Value.Sign >= 0, IsBigEndian);

        /// <summary>
        /// Attempts to encode the value into <paramref name="Destination"/> as unsigned bytes.
        /// </summary>
        public bool TryWriteBytes(Span<byte> Destination, out int BytesWritten, bool IsBigEndian = true)
            => Value.TryWriteBytes(Destination, out BytesWritten, isUnsigned: Value.Sign >= 0, isBigEndian: IsBigEndian);

        /// <summary>
        /// Formats the magnitude of the value as a lowercase hexadecimal string with leading
        /// zeros stripped. Zero is <c>0x0</c> (or <c>0</c> without the prefix), the JSON-RPC
        /// quantity form; before version 2.0.0 it was an empty digit string.
        /// </summary>
        public string AsHex(bool Prefixed = true)
        {
            var Hex = $"{BigInteger.Abs(Value):x}".TrimStart('0');

            var Digits = Hex.Length is 0
                ? "0"
                : Hex;

            return Prefixed
                ? $"0x{Digits}"
                : Digits;
        }

        /// <summary>
        /// Formats the value as a fixed-width lowercase hexadecimal string with exactly
        /// <c>Width * 2</c> hex characters, left-padded with zero nibbles.
        /// </summary>
        public string AsPaddedHex(int Width, bool Prefixed = true)
            => Value.ToBytes(IsBigEndian: true).AsPaddedHex(Width, Prefixed);
    }
}
