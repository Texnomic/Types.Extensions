namespace Texnomic.Types.Extensions;

/// <summary>
/// Hexadecimal parsing extensions for <see cref="ReadOnlySpan{T}"/> of <see cref="char"/>.
/// </summary>
/// <remarks>
/// <para>
/// All members assume a leading <c>0x</c> prefix on the input.
/// </para>
/// <para>
/// Odd-length payloads (after stripping the prefix) are aligned to an even length by
/// overwriting the <c>'x'</c> in the prefix with a <c>'0'</c> nibble in place via
/// <see cref="MemoryMarshal.CreateSpan{T}(ref T, int)"/>. This avoids an allocation but
/// mutates the underlying character storage — the input span must therefore back writable
/// memory (a heap-allocated <see cref="string"/>'s interior qualifies on .NET, but
/// caller-provided stack-allocated spans should be treated as consumed after the call).
/// </para>
/// </remarks>
public static class StringReadOnlySpanExtensions
{
    extension(ReadOnlySpan<char> Value)
    {
        /// <summary>Parses the <c>0x</c>-prefixed hex span into a <see cref="BigDecimal"/> via the unsigned 256-bit path.</summary>
        public BigDecimal HexToBigDecimal() => Value.HexToBytes().ToBigInteger();

        /// <summary>
        /// Parses the <c>0x</c>-prefixed hex span into an unsigned 256-bit word. The digits are
        /// read directly: nothing is allocated and the input is not modified, whatever its length.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The first two characters must be <c>0x</c>, <c>0X</c> or <c>00</c>. The last form is
        /// accepted on purpose: <c>HexToBytes</c> aligns an odd-length payload by overwriting
        /// the <c>x</c> with a <c>0</c> in place, so a string that has been through it reads
        /// <c>00abc</c>, and must still parse to the same value.
        /// </para>
        /// <para>
        /// Up to 64 digits follow the prefix, in either letter case, with or without leading
        /// zeros. A bare prefix with no digits is rejected: at least one digit is required.
        /// </para>
        /// </remarks>
        /// <exception cref="FormatException">The text does not start with <c>0x</c>, <c>0X</c> or <c>00</c>, no digit follows the prefix, or a character after it is not a hexadecimal digit.</exception>
        /// <exception cref="ArgumentException">There are more than 64 hexadecimal digits.</exception>
        public UInt256 HexToUInt256()
        {
            if (Value.Length < 2 || Value[0] is not '0' || Value[1] is not ('x' or 'X' or '0'))
                throw new FormatException("The Text Does Not Start With The 0x Prefix.");

            return ParseHexDigits(Value[2..]);
        }

        /// <summary>
        /// Parses the <c>0x</c>-prefixed hex span into a signed 256-bit word in two's complement:
        /// the sign is bit 255. Fewer than 64 digits are zero-extended, so <c>0xff</c> is 255.
        /// </summary>
        /// <exception cref="FormatException">No digit follows the prefix.</exception>
        /// <exception cref="ArgumentException">There are more than 64 hexadecimal digits.</exception>
        public Int256 HexToInt256()
        {
            var Bytes = Value.HexToBytes();

            if (Bytes.Length is 0)
                throw new FormatException("The Value Has No Digit After The 0x Prefix.");

            return Bytes.ToInt256();
        }

        /// <summary>Parses the <c>0x</c>-prefixed hex span into an unsigned 64-bit integer.</summary>
        public ulong HexToUInt64() => Value.HexToBytes().ToUInt64();

        /// <summary>Parses the <c>0x</c>-prefixed hex span into a signed 64-bit integer.</summary>
        public long HexToInt64() => Value.HexToBytes().ToInt64();

        /// <summary>Parses the <c>0x</c>-prefixed hex span into an unsigned 32-bit integer.</summary>
        public uint HexToUInt32() => Value.HexToBytes().ToUInt32();

        /// <summary>Parses the <c>0x</c>-prefixed hex span into a signed 32-bit integer.</summary>
        public int HexToInt32() => Value.HexToBytes().ToInt32();

        /// <summary>
        /// Parses a <c>0x</c>-prefixed hex span into a byte array. Odd-length payloads are
        /// aligned in place; see the class remarks for the memory model.
        /// </summary>
        /// <returns>The decoded bytes.</returns>
        public byte[] HexToBytes()
        {
            Value = (Value.Length - 2) % 2 == 0 ? Value[2..] : Align(Value[1..]);

            return Convert.FromHexString(Value);
        }
    }

    /// <summary>Reads 1 to 64 hexadecimal digits, most significant first, into a word.</summary>
    internal static UInt256 ParseHexDigits(ReadOnlySpan<char> Digits)
    {
        if (Digits.IsEmpty)
            throw new FormatException("The Value Has No Digit After The 0x Prefix.");

        if (Digits.Length > UInt256.Size * 2)
            throw new ArgumentException($"A {nameof(UInt256)} Takes At Most {UInt256.Size * 2} Hexadecimal Digits, Got {Digits.Length}.");

        Span<ulong> Limbs = stackalloc ulong[4];

        Limbs.Clear();

        // The last digit is the least significant nibble: digit N from the end lands in
        // limb N / 16, shifted by (N % 16) * 4 bits.
        for (var Position = 0; Position < Digits.Length; Position++)
            Limbs[Position >> 4] |= HexDigit(Digits[Digits.Length - 1 - Position]) << ((Position & 15) * 4);

        return new UInt256(Limbs[0], Limbs[1], Limbs[2], Limbs[3]);
    }

    private static ulong HexDigit(char Digit)
        => Digit switch
        {
            >= '0' and <= '9' => (ulong)(Digit - '0'),
            >= 'a' and <= 'f' => (ulong)(Digit - 'a' + 10),
            >= 'A' and <= 'F' => (ulong)(Digit - 'A' + 10),
            _ => throw new FormatException($"The Character '{Digit}' Is Not A Hexadecimal Digit."),
        };

    /// <summary>
    /// Pads an odd-length hex payload by overwriting the first character of the supplied span
    /// with <c>'0'</c>, returning a span of the same length whose first nibble is now zero.
    /// </summary>
    /// <remarks>
    /// Uses <see cref="MemoryMarshal.CreateSpan{T}(ref T, int)"/> to obtain a writable view of
    /// what was passed as a read-only span — the caller's memory is mutated.
    /// </remarks>
    private static Span<char> Align(ReadOnlySpan<char> Value)
    {
        var Span = MemoryMarshal.CreateSpan(ref MemoryMarshal.GetReference(Value), Value.Length);

        Span[0] = '0';

        return Span;
    }
}
