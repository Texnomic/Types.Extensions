namespace Texnomic.Types.Extensions;

public readonly partial struct Int256
{
    private static readonly BigInteger Mask256 = (BigInteger.One << BitCount) - BigInteger.One;

    // ───────────────────────────── Binary integer ─────────────────────────────

    /// <summary>Whether the value is even.</summary>
    /// <param name="Value">The value to test.</param>
    public static bool IsEvenInteger(Int256 Value) => UInt256.IsEvenInteger(Value.Bits);

    /// <summary>Whether the value is odd.</summary>
    /// <param name="Value">The value to test.</param>
    public static bool IsOddInteger(Int256 Value) => UInt256.IsOddInteger(Value.Bits);

    /// <summary>Whether the value is a positive power of two. No negative value is one.</summary>
    /// <param name="Value">The value to test.</param>
    public static bool IsPow2(Int256 Value) => Value.IsNegative is false && UInt256.IsPow2(Value.Bits);

    /// <summary>Returns the base-2 logarithm rounded down: the index of the highest set bit. Zero gives zero.</summary>
    /// <param name="Value">The value whose logarithm is taken.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="Value"/> is negative.</exception>
    public static Int256 Log2(Int256 Value)
        => Value.IsNegative
            ? throw new ArgumentOutOfRangeException(nameof(Value), "The Logarithm Of A Negative Value Is Not Defined.")
            : new Int256(UInt256.Log2(Value.Bits));

    /// <summary>Returns the number of bits that are set in the two's complement encoding.</summary>
    /// <param name="Value">The value to count in.</param>
    public static Int256 PopCount(Int256 Value) => new(UInt256.PopCount(Value.Bits));

    /// <summary>Returns the number of zero bits above the highest set bit: 0 for a negative value, 256 for zero.</summary>
    /// <param name="Value">The value to count in.</param>
    public static Int256 LeadingZeroCount(Int256 Value) => new(UInt256.LeadingZeroCount(Value.Bits));

    /// <summary>Returns the number of zero bits below the lowest set bit; 256 for zero.</summary>
    /// <param name="Value">The value to count in.</param>
    public static Int256 TrailingZeroCount(Int256 Value) => new(UInt256.TrailingZeroCount(Value.Bits));

    /// <summary>Returns the larger of two values.</summary>
    /// <param name="Left">The first value.</param>
    /// <param name="Right">The second value.</param>
    public static Int256 Max(Int256 Left, Int256 Right)
        => Left >= Right
            ? Left
            : Right;

    /// <summary>Returns the smaller of two values.</summary>
    /// <param name="Left">The first value.</param>
    /// <param name="Right">The second value.</param>
    public static Int256 Min(Int256 Left, Int256 Right)
        => Left <= Right
            ? Left
            : Right;

    /// <summary>Returns the size of the value in bytes: always 32.</summary>
    public int GetByteCount() => Size;

    /// <summary>
    /// Returns the number of bits needed to hold the value in two's complement, sign bit
    /// included for a negative value: 0 for zero, 1 for -1, 255 for the largest value and 256
    /// for the smallest, as <see cref="Int128"/> counts them.
    /// </summary>
    public int GetShortestBitLength()
        => IsNegative
            ? BitCount + 1 - LeadingZeros(~Bits)
            : BitCount - LeadingZeros(Bits);

    /// <summary>Writes the value as exactly 32 bytes of big-endian two's complement.</summary>
    /// <param name="destination">The buffer to write to.</param>
    /// <param name="bytesWritten">32 on success, otherwise 0.</param>
    /// <returns><c>false</c> when <paramref name="destination"/> is shorter than 32 bytes.</returns>
    public bool TryWriteBigEndian(Span<byte> destination, out int bytesWritten)
        => Bits.TryWriteBigEndian(destination, out bytesWritten);

    /// <summary>Writes the value as exactly 32 bytes of little-endian two's complement.</summary>
    /// <param name="destination">The buffer to write to.</param>
    /// <param name="bytesWritten">32 on success, otherwise 0.</param>
    /// <returns><c>false</c> when <paramref name="destination"/> is shorter than 32 bytes.</returns>
    public bool TryWriteLittleEndian(Span<byte> destination, out int bytesWritten)
        => Bits.TryWriteLittleEndian(destination, out bytesWritten);

    /// <summary>
    /// Reads a big-endian integer of any length, as the generic math contract defines it: a
    /// signed input is two's complement at its own length, so the single byte <c>0xff</c> is
    /// -1 here. (The constructor and <c>ToInt256</c> read a word and zero-extend instead.)
    /// Fails when the integer is outside the range of the type.
    /// </summary>
    /// <param name="source">The big-endian bytes.</param>
    /// <param name="isUnsigned">Whether <paramref name="source"/> is unsigned; otherwise two's complement.</param>
    /// <param name="value">The value read, or zero on failure.</param>
    public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out Int256 value)
    {
        value = default;

        var Negative = isUnsigned is false && source.Length > 0 && (source[0] & 0x80) is not 0;

        var Fill = Negative ? (byte)0xff : (byte)0x00;

        if (source.Length > Size)
        {
            if (source[..^Size].ContainsAnyExcept(Fill))
                return false;

            source = source[^Size..];
        }

        Span<byte> Buffer = stackalloc byte[Size];

        Buffer.Fill(Fill);

        source.CopyTo(Buffer[(Size - source.Length)..]);

        var Read = new Int256(Buffer);

        // The bytes kept must still carry the sign that the bytes dropped, or the input, declared.
        if (Read.IsNegative != Negative)
            return false;

        value = Read;

        return true;
    }

    /// <summary>
    /// Reads a little-endian integer of any length, as the generic math contract defines it: a
    /// signed input is two's complement at its own length. Fails when the integer is outside
    /// the range of the type.
    /// </summary>
    /// <param name="source">The little-endian bytes.</param>
    /// <param name="isUnsigned">Whether <paramref name="source"/> is unsigned; otherwise two's complement.</param>
    /// <param name="value">The value read, or zero on failure.</param>
    public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out Int256 value)
    {
        value = default;

        var Negative = isUnsigned is false && source.Length > 0 && (source[^1] & 0x80) is not 0;

        var Fill = Negative ? (byte)0xff : (byte)0x00;

        if (source.Length > Size)
        {
            if (source[Size..].ContainsAnyExcept(Fill))
                return false;

            source = source[..Size];
        }

        Span<byte> Buffer = stackalloc byte[Size];

        Buffer.Fill(Fill);

        source.CopyTo(Buffer);

        Buffer.Reverse();

        var Read = new Int256(Buffer);

        if (Read.IsNegative != Negative)
            return false;

        value = Read;

        return true;
    }

    private static int LeadingZeros(UInt256 Value) => (int)(ulong)UInt256.LeadingZeroCount(Value);

    // ───────────────────────────── Number base ─────────────────────────────

    static Int256 IAdditiveIdentity<Int256, Int256>.AdditiveIdentity => Zero;

    static Int256 IMultiplicativeIdentity<Int256, Int256>.MultiplicativeIdentity => One;

    static int INumberBase<Int256>.Radix => 2;

    static bool INumberBase<Int256>.IsCanonical(Int256 Value) => true;

    static bool INumberBase<Int256>.IsComplexNumber(Int256 Value) => false;

    static bool INumberBase<Int256>.IsFinite(Int256 Value) => true;

    static bool INumberBase<Int256>.IsImaginaryNumber(Int256 Value) => false;

    static bool INumberBase<Int256>.IsInfinity(Int256 Value) => false;

    static bool INumberBase<Int256>.IsInteger(Int256 Value) => true;

    static bool INumberBase<Int256>.IsNaN(Int256 Value) => false;

    static bool INumberBase<Int256>.IsNegative(Int256 Value) => Value.IsNegative;

    static bool INumberBase<Int256>.IsNegativeInfinity(Int256 Value) => false;

    static bool INumberBase<Int256>.IsNormal(Int256 Value) => Value.IsZero is false;

    static bool INumberBase<Int256>.IsPositive(Int256 Value) => Value.IsNegative is false;

    static bool INumberBase<Int256>.IsPositiveInfinity(Int256 Value) => false;

    static bool INumberBase<Int256>.IsRealNumber(Int256 Value) => true;

    static bool INumberBase<Int256>.IsSubnormal(Int256 Value) => false;

    static bool INumberBase<Int256>.IsZero(Int256 Value) => Value.IsZero;

    // The magnitudes are compared as unsigned words, so the smallest value, whose magnitude
    // does not fit this type, still compares as the largest magnitude. Between a value and
    // its negation the positive one counts as larger, as on the built-in signed integers.

    static Int256 INumberBase<Int256>.MaxMagnitude(Int256 Left, Int256 Right) => MaxMagnitude(Left, Right);

    static Int256 INumberBase<Int256>.MaxMagnitudeNumber(Int256 Left, Int256 Right) => MaxMagnitude(Left, Right);

    static Int256 INumberBase<Int256>.MinMagnitude(Int256 Left, Int256 Right) => MinMagnitude(Left, Right);

    static Int256 INumberBase<Int256>.MinMagnitudeNumber(Int256 Left, Int256 Right) => MinMagnitude(Left, Right);

    private static Int256 MaxMagnitude(Int256 Left, Int256 Right)
    {
        var Order = Left.Magnitude.CompareTo(Right.Magnitude);

        return Order > 0 || (Order is 0 && Left.IsNegative is false)
            ? Left
            : Right;
    }

    private static Int256 MinMagnitude(Int256 Left, Int256 Right)
    {
        var Order = Left.Magnitude.CompareTo(Right.Magnitude);

        return Order < 0 || (Order is 0 && Left.IsNegative)
            ? Left
            : Right;
    }

    // ───────────────────────────── Generic conversions ─────────────────────────────
    //
    // Every supported conversion goes through BigInteger, which already converts to and from
    // each built-in integer type, and to which UInt256 converts itself. Conversions allocate;
    // arithmetic does not use them.

    static bool INumberBase<Int256>.TryConvertFromChecked<TOther>(TOther Value, out Int256 Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        Result = FromBigInteger(BigInteger.CreateChecked(Value));

        return true;
    }

    static bool INumberBase<Int256>.TryConvertFromSaturating<TOther>(TOther Value, out Int256 Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        var Wide = BigInteger.CreateChecked(Value);

        Result = Wide < MinNumber
            ? MinValue
            : Wide > MaxNumber
                ? MaxValue
                : FromBigInteger(Wide);

        return true;
    }

    static bool INumberBase<Int256>.TryConvertFromTruncating<TOther>(TOther Value, out Int256 Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        // BigInteger's bitwise AND treats a negative operand as infinite two's complement, so
        // the mask keeps the low 256 bits of any value; they are then read as signed.
        Result = new Int256(UInt256.FromBigInteger(BigInteger.CreateChecked(Value) & Mask256));

        return true;
    }

    static bool INumberBase<Int256>.TryConvertToChecked<TOther>(Int256 Value, out TOther Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        Result = TOther.CreateChecked(Value.ToBigInteger());

        return true;
    }

    static bool INumberBase<Int256>.TryConvertToSaturating<TOther>(Int256 Value, out TOther Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        Result = TOther.CreateSaturating(Value.ToBigInteger());

        return true;
    }

    static bool INumberBase<Int256>.TryConvertToTruncating<TOther>(Int256 Value, out TOther Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        Result = TOther.CreateTruncating(Value.ToBigInteger());

        return true;
    }

    private static bool IsConvertible<TOther>()
        => typeof(TOther) == typeof(byte)
           || typeof(TOther) == typeof(sbyte)
           || typeof(TOther) == typeof(short)
           || typeof(TOther) == typeof(ushort)
           || typeof(TOther) == typeof(int)
           || typeof(TOther) == typeof(uint)
           || typeof(TOther) == typeof(long)
           || typeof(TOther) == typeof(ulong)
           || typeof(TOther) == typeof(nint)
           || typeof(TOther) == typeof(nuint)
           || typeof(TOther) == typeof(Int128)
           || typeof(TOther) == typeof(UInt128)
           || typeof(TOther) == typeof(char)
           || typeof(TOther) == typeof(BigInteger)
           || typeof(TOther) == typeof(UInt256);
}
