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
        /// <exception cref="JsonException">The value cannot be read; the inner exception says why.</exception>
        public BigDecimal GetHexBigDecimal()
        {
            try
            {
                return Reader.GetHexBytes().ToBigInteger().ToBigDecimal();
            }
            catch (Exception Error) when (IsMalformed(Error))
            {
                throw Malformed($"Hexadecimal Quantity", Error);
            }
        }

        /// <summary>Reads the current token as a hex string and scales it by <paramref name="Denominator"/>.</summary>
        /// <param name="Denominator">The denominator applied during conversion.</param>
        /// <exception cref="JsonException">The value cannot be read; the inner exception says why.</exception>
        public BigDecimal GetHexBigDecimal(BigInteger Denominator)
        {
            try
            {
                return Reader.GetHexBytes().ToBigInteger().ToBigDecimal(Denominator);
            }
            catch (Exception Error) when (IsMalformed(Error))
            {
                throw Malformed($"Hexadecimal Quantity", Error);
            }
        }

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
        /// <exception cref="JsonException">
        /// The token is not a string or a property name, the prefix is missing, a character
        /// after it is not a hexadecimal digit, or there are more than 64 digits. The inner
        /// exception says which.
        /// </exception>
        public UInt256 GetHexUInt256()
        {
            try
            {
                return ReadHexUInt256(Reader);
            }
            catch (Exception Error) when (IsMalformed(Error))
            {
                throw Malformed($"{nameof(UInt256)} Quantity", Error);
            }
        }

        /// <summary>
        /// Reads the current token, a <c>0x</c>-prefixed hex string or property name, as a signed
        /// 256-bit word in two's complement: the sign is bit 255, and fewer than 64 digits are
        /// zero-extended. It accepts exactly what <c>GetHexUInt256</c> accepts.
        /// </summary>
        /// <exception cref="JsonException">The token is not a string or a property name, or the value is not a prefixed hexadecimal word of up to 64 digits.</exception>
        public Int256 GetHexInt256() => Reader.GetHexUInt256().AsSigned();

        /// <summary>Reads the current token as an unsigned 64-bit integer.</summary>
        /// <exception cref="JsonException">The value cannot be read; the inner exception says why.</exception>
        public ulong GetHexUInt64()
        {
            try
            {
                return Reader.GetHexBytes().ToUInt64();
            }
            catch (Exception Error) when (IsMalformed(Error))
            {
                throw Malformed($"{nameof(UInt64)} Quantity", Error);
            }
        }

        /// <summary>Reads the current token as a signed 64-bit integer.</summary>
        /// <exception cref="JsonException">The value cannot be read; the inner exception says why.</exception>
        public long GetHexInt64()
        {
            try
            {
                return Reader.GetHexBytes().ToInt64();
            }
            catch (Exception Error) when (IsMalformed(Error))
            {
                throw Malformed($"{nameof(Int64)} Quantity", Error);
            }
        }

        /// <summary>Reads the current token as an unsigned 32-bit integer.</summary>
        /// <exception cref="JsonException">The value cannot be read; the inner exception says why.</exception>
        public uint GetHexUInt32()
        {
            try
            {
                return Reader.GetHexBytes().ToUInt32();
            }
            catch (Exception Error) when (IsMalformed(Error))
            {
                throw Malformed($"{nameof(UInt32)} Quantity", Error);
            }
        }

        /// <summary>Reads the current token as a signed 32-bit integer.</summary>
        /// <exception cref="JsonException">The value cannot be read; the inner exception says why.</exception>
        public int GetHexInt32()
        {
            try
            {
                return Reader.GetHexBytes().ToInt32();
            }
            catch (Exception Error) when (IsMalformed(Error))
            {
                throw Malformed($"{nameof(Int32)} Quantity", Error);
            }
        }

        /// <summary>
        /// Reads the current token as a <c>0x</c>-prefixed hex string and decodes it to a byte array.
        /// </summary>
        /// <remarks>
        /// The token must be a string or a property name and must start with <c>0x</c> or
        /// <c>0X</c>; a bare prefix is an empty array. The other hex readers of this class, and
        /// the <c>BigInteger</c> and <c>byte[]</c> converters, read through this member and so
        /// follow the same rule.
        /// </remarks>
        /// <exception cref="JsonException">
        /// The token is not a string or a property name, the prefix is missing, or a character
        /// after it is not a hexadecimal digit. The inner exception says which.
        /// </exception>
        public byte[] GetHexBytes()
        {
            try
            {
                RequireHexString(Reader);

                return Reader.GetStringOptimized().HexToBytes();
            }
            catch (Exception Error) when (IsMalformed(Error))
            {
                throw Malformed($"Hexadecimal Byte String", Error);
            }
        }

        /// <summary>
        /// Reads the current token's value as a <see cref="string"/>, interning it through
        /// <see cref="StringPool.Shared"/> so that repeated values share a single allocation.
        /// </summary>
        public string GetStringOptimized() => StringPool.Shared.GetOrAdd(Reader.ValueSpan, Encoding.UTF8);
    }

    /// <summary>
    /// Wraps a failure to read a value. The reader extensions are called from converters during
    /// deserialization, where callers catch <see cref="JsonException"/>; System.Text.Json does
    /// not wrap exceptions thrown by code outside its own reader.
    /// </summary>
    /// <summary>
    /// Whether an exception means the JSON value itself is bad: not hexadecimal, too long, too
    /// large for the target type, too short to hold the prefix, or the wrong kind of token.
    /// The list is explicit so that anything else, a bug in this library included, is not
    /// reported as malformed input.
    /// </summary>
    private static bool IsMalformed(Exception Error)
        => Error is FormatException
            or OverflowException
            or ArgumentException
            or IndexOutOfRangeException
            or InvalidOperationException;

    private static JsonException Malformed(string Kind, Exception Error)
        => new($"The JSON Value Is Not A {Kind}: {Error.Message}", Error);

    /// <summary>
    /// Checks that the current token is a string or a property name that starts with the
    /// <c>0x</c> prefix, throwing the specific exception for each way it can fail.
    /// </summary>
    private static void RequireHexString(Utf8JsonReader Reader)
    {
        if (Reader.TokenType is not (JsonTokenType.String or JsonTokenType.PropertyName))
            throw new InvalidOperationException($"A Hexadecimal Value Is Read From A String Token, Not From {Reader.TokenType}.");

        if (HasHexPrefix(Reader) is false)
            throw new FormatException("The Value Does Not Start With The 0x Prefix.");
    }

    /// <summary>
    /// Looks at the token's own bytes, not at a pooled string: a pooled string may already have
    /// been aligned in place by an earlier read, which overwrites its prefix. The bytes are the
    /// raw ones, as these readers have always decoded them: a value written with JSON escape
    /// sequences is not unescaped and is rejected.
    /// </summary>
    private static bool HasHexPrefix(Utf8JsonReader Reader)
    {
        Span<byte> Prefix = stackalloc byte[2];

        if (Reader.HasValueSequence)
        {
            if (Reader.ValueSequence.Length < 2)
                return false;

            Reader.ValueSequence.Slice(0, 2).CopyTo(Prefix);
        }
        else
        {
            if (Reader.ValueSpan.Length < 2)
                return false;

            Reader.ValueSpan[..2].CopyTo(Prefix);
        }

        return Prefix[0] is (byte)'0' && Prefix[1] is (byte)'x' or (byte)'X';
    }

    /// <summary>
    /// Parses the current string or property-name token as a <c>0x</c>-prefixed word, throwing
    /// the specific exception for each way it can be malformed.
    /// </summary>
    private static UInt256 ReadHexUInt256(Utf8JsonReader Reader)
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
}
