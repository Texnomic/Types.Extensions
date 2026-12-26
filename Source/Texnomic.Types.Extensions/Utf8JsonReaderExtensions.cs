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

        /// <summary>
        /// Reads the current token, a <c>0x</c>-prefixed hex string or property name, as an
        /// unsigned 256-bit word.
        /// </summary>
        /// <remarks>
        /// The token's UTF-8 bytes are parsed directly. No string is created and the shared
        /// string pool is not used, so the result does not depend on what another reader has
        /// done to a pooled string. JSON escape sequences are decoded first. The prefix is
        /// required and may be <c>0x</c> or <c>0X</c>; a bare prefix is zero.
        /// </remarks>
        /// <exception cref="InvalidOperationException">The token is not a string or a property name.</exception>
        /// <exception cref="FormatException">The prefix is missing, or a character after it is not a hexadecimal digit.</exception>
        /// <exception cref="ArgumentException">There are more than 64 hexadecimal digits.</exception>
        public UInt256 GetHexUInt256()
        {
            if (Reader.TokenType is not (JsonTokenType.String or JsonTokenType.PropertyName))
                throw new InvalidOperationException($"A {nameof(UInt256)} Is Read From A String Token, Not From {Reader.TokenType}.");

            // The prefix and 64 digits; an escaped character takes at most six bytes ("\u0030").
            const int Longest = (UInt256.Size * 2) + 2;

            const int LongestEscaped = Longest * 6;

            Span<byte> Buffer = stackalloc byte[LongestEscaped];

            var RawLength = Reader.HasValueSequence
                ? Reader.ValueSequence.Length
                : Reader.ValueSpan.Length;

            var Limit = Reader.ValueIsEscaped
                ? LongestEscaped
                : Longest;

            if (RawLength > Limit)
                throw new ArgumentException($"A {nameof(UInt256)} Takes At Most {UInt256.Size * 2} Hexadecimal Digits.");

            // CopyString unescapes, and handles a value split across buffer segments.
            var Length = Reader.CopyString(Buffer);

            if (Length > Longest)
                throw new ArgumentException($"A {nameof(UInt256)} Takes At Most {UInt256.Size * 2} Hexadecimal Digits.");

            var Text = Buffer[..Length];

            if (Text.Length < 2 || Text[0] is not (byte)'0' || Text[1] is not ((byte)'x' or (byte)'X'))
                throw new FormatException("The Value Does Not Start With The 0x Prefix.");

            Span<char> Digits = stackalloc char[UInt256.Size * 2];

            var Count = Text.Length - 2;

            for (var Index = 0; Index < Count; Index++)
                Digits[Index] = (char)Text[Index + 2];

            return StringReadOnlySpanExtensions.ParseHexDigits(Digits[..Count]);
        }

        /// <summary>
        /// Reads the current token as a signed 256-bit word in two's complement: the sign is bit
        /// 255, and fewer than 64 digits are zero-extended.
        /// </summary>
        /// <exception cref="ArgumentException">There are more than 64 hexadecimal digits.</exception>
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
