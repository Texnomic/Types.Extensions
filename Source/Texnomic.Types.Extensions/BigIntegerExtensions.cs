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

        /// <summary>
        /// Encodes the value into its minimal byte representation: unsigned for a value that is
        /// not negative, two's complement for a negative one.
        /// </summary>
        /// <remarks>
        /// The result does not say which of the two it is: 255 and -1 are both the single byte
        /// <c>0xff</c>. To write a signed value that <c>ToInt256</c> reads back, use
        /// <c>ToInt256Bytes</c>.
        /// </remarks>
        public byte[] ToBytes(bool IsBigEndian = true)
            => Value.ToByteArray(Value.Sign >= 0, IsBigEndian);

        /// <summary>
        /// Attempts to encode the value into <paramref name="Destination"/> as unsigned bytes.
        /// </summary>
        public bool TryWriteBytes(Span<byte> Destination, out int BytesWritten, bool IsBigEndian = true)
            => Value.TryWriteBytes(Destination, out BytesWritten, isUnsigned: Value.Sign >= 0, isBigEndian: IsBigEndian);

        /// <summary>
        /// Encodes the value as one signed 256-bit word: exactly 32 bytes of two's complement,
        /// sign-extended. This is the write side of <c>ToInt256</c>, and the pair round-trips
        /// every value from -2^255 to 2^255 - 1; -1 is 32 bytes of <c>0xff</c>, and 255 is 31
        /// zero bytes and <c>0xff</c>.
        /// </summary>
        /// <param name="IsBigEndian">Whether the most significant byte comes first.</param>
        /// <exception cref="OverflowException">The value is below -2^255 or above 2^255 - 1.</exception>
        public byte[] ToInt256Bytes(bool IsBigEndian = true)
        {
            var Bytes = new byte[UInt256.Size];

            WriteInt256(Value, Bytes, IsBigEndian);

            return Bytes;
        }

        /// <summary>
        /// Attempts to write the value as one signed 256-bit word: exactly 32 bytes of two's
        /// complement, sign-extended.
        /// </summary>
        /// <param name="Destination">The buffer to write to.</param>
        /// <param name="BytesWritten">32 on success, otherwise 0.</param>
        /// <param name="IsBigEndian">Whether the most significant byte comes first.</param>
        /// <returns><c>false</c> when <paramref name="Destination"/> is shorter than 32 bytes.</returns>
        /// <exception cref="OverflowException">The value is below -2^255 or above 2^255 - 1.</exception>
        public bool TryWriteInt256Bytes(Span<byte> Destination, out int BytesWritten, bool IsBigEndian = true)
        {
            // The range is checked before the buffer, so a value that is not a signed word is
            // an error whatever the buffer, as it is for ToInt256Bytes and AsInt256Hex.
            ThrowIfNotInt256(Value);

            if (Destination.Length < UInt256.Size)
            {
                BytesWritten = 0;

                return false;
            }

            WriteInt256(Value, Destination[..UInt256.Size], IsBigEndian);

            BytesWritten = UInt256.Size;

            return true;
        }

        /// <summary>
        /// Formats the value as one signed 256-bit word: 64 lowercase hexadecimal digits of
        /// big-endian two's complement. -1 is 64 <c>f</c> digits.
        /// </summary>
        /// <param name="Prefixed">Whether to write the <c>0x</c> prefix.</param>
        /// <exception cref="OverflowException">The value is below -2^255 or above 2^255 - 1.</exception>
        public string AsInt256Hex(bool Prefixed = true) => Value.ToInt256Bytes().AsHex(Prefixed);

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

    private static readonly BigInteger MinInt256 = -(BigInteger.One << 255);

    private static readonly BigInteger MaxInt256 = (BigInteger.One << 255) - BigInteger.One;

    /// <summary>Writes a signed word into exactly 32 bytes, filling above the value with its sign.</summary>
    private static void WriteInt256(BigInteger Value, Span<byte> Word, bool IsBigEndian)
    {
        ThrowIfNotInt256(Value);

        // Minimal two's complement is at most 32 bytes in this range.
        Span<byte> Minimal = stackalloc byte[UInt256.Size];

        Value.TryWriteBytes(Minimal, out var Length, isUnsigned: false, isBigEndian: IsBigEndian);

        Word.Fill(Value.Sign < 0 ? (byte)0xff : (byte)0x00);

        var Target = IsBigEndian
            ? Word[(UInt256.Size - Length)..]
            : Word[..Length];

        Minimal[..Length].CopyTo(Target);
    }

    private static void ThrowIfNotInt256(BigInteger Value)
    {
        if (Value < MinInt256 || Value > MaxInt256)
            throw new OverflowException("The Value Does Not Fit In A Signed 256-Bit Word.");
    }
}
