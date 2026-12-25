namespace Texnomic.Types.Extensions;

public readonly partial struct UInt256
{
    private static readonly BigInteger Modulus256 = BigInteger.One << BitCount;

    // ───────────────────────────── Binary integer ─────────────────────────────

    /// <summary>Whether the value is even.</summary>
    /// <param name="Value">The value to test.</param>
    public static bool IsEvenInteger(UInt256 Value) => (Value.Limb0 & 1) is 0;

    /// <summary>Whether the value is odd.</summary>
    /// <param name="Value">The value to test.</param>
    public static bool IsOddInteger(UInt256 Value) => (Value.Limb0 & 1) is 1;

    /// <summary>Whether the value is a power of two, that is, has exactly one bit set.</summary>
    /// <param name="Value">The value to test.</param>
    public static bool IsPow2(UInt256 Value) => Value.CountSetBits() is 1;

    /// <summary>Returns the base-2 logarithm rounded down: the index of the highest set bit. Zero gives zero.</summary>
    /// <param name="Value">The value whose logarithm is taken.</param>
    public static UInt256 Log2(UInt256 Value)
        => Value.IsZero
            ? Zero
            : new UInt256((ulong)(BitCount - 1 - Value.CountLeadingZeros()));

    /// <summary>Returns the number of bits that are set.</summary>
    /// <param name="Value">The value to count in.</param>
    public static UInt256 PopCount(UInt256 Value) => new((ulong)Value.CountSetBits());

    /// <summary>Returns the number of zero bits above the highest set bit; 256 for zero.</summary>
    /// <param name="Value">The value to count in.</param>
    public static UInt256 LeadingZeroCount(UInt256 Value) => new((ulong)Value.CountLeadingZeros());

    /// <summary>Returns the number of zero bits below the lowest set bit; 256 for zero.</summary>
    /// <param name="Value">The value to count in.</param>
    public static UInt256 TrailingZeroCount(UInt256 Value) => new((ulong)Value.CountTrailingZeros());

    /// <summary>Returns the larger of two values.</summary>
    /// <param name="Left">The first value.</param>
    /// <param name="Right">The second value.</param>
    public static UInt256 Max(UInt256 Left, UInt256 Right)
        => Left >= Right
            ? Left
            : Right;

    /// <summary>Returns the smaller of two values.</summary>
    /// <param name="Left">The first value.</param>
    /// <param name="Right">The second value.</param>
    public static UInt256 Min(UInt256 Left, UInt256 Right)
        => Left <= Right
            ? Left
            : Right;

    /// <summary>Returns the size of the value in bytes: always 32.</summary>
    public int GetByteCount() => Size;

    /// <summary>Returns the number of bits needed to hold the value: 0 for zero, 256 for the largest value.</summary>
    public int GetShortestBitLength() => BitCount - CountLeadingZeros();

    /// <summary>Writes the value as exactly 32 big-endian bytes.</summary>
    /// <param name="destination">The buffer to write to.</param>
    /// <param name="bytesWritten">32 on success, otherwise 0.</param>
    /// <returns><c>false</c> when <paramref name="destination"/> is shorter than 32 bytes.</returns>
    public bool TryWriteBigEndian(Span<byte> destination, out int bytesWritten)
    {
        if (destination.Length < Size)
        {
            bytesWritten = 0;

            return false;
        }

        WriteBigEndian(destination);

        bytesWritten = Size;

        return true;
    }

    /// <summary>Writes the value as exactly 32 little-endian bytes.</summary>
    /// <param name="destination">The buffer to write to.</param>
    /// <param name="bytesWritten">32 on success, otherwise 0.</param>
    /// <returns><c>false</c> when <paramref name="destination"/> is shorter than 32 bytes.</returns>
    public bool TryWriteLittleEndian(Span<byte> destination, out int bytesWritten)
    {
        if (destination.Length < Size)
        {
            bytesWritten = 0;

            return false;
        }

        BinaryPrimitives.WriteUInt64LittleEndian(destination, Limb0);

        BinaryPrimitives.WriteUInt64LittleEndian(destination[8..], Limb1);

        BinaryPrimitives.WriteUInt64LittleEndian(destination[16..], Limb2);

        BinaryPrimitives.WriteUInt64LittleEndian(destination[24..], Limb3);

        bytesWritten = Size;

        return true;
    }

    /// <summary>
    /// Reads a big-endian integer of any length. Fails when the integer does not fit: it is
    /// negative (signed input with the top bit set) or has a non-zero byte above the low 32.
    /// </summary>
    /// <param name="source">The big-endian bytes.</param>
    /// <param name="isUnsigned">Whether <paramref name="source"/> is unsigned; otherwise two's complement.</param>
    /// <param name="value">The value read, or zero on failure.</param>
    public static bool TryReadBigEndian(ReadOnlySpan<byte> source, bool isUnsigned, out UInt256 value)
    {
        value = default;

        if (isUnsigned is false && source.Length > 0 && (source[0] & 0x80) is not 0)
            return false;

        if (source.Length > Size)
        {
            if (source[..^Size].ContainsAnyExcept((byte)0))
                return false;

            source = source[^Size..];
        }

        value = new UInt256(source);

        return true;
    }

    /// <summary>
    /// Reads a little-endian integer of any length. Fails when the integer does not fit: it is
    /// negative (signed input with the top bit set) or has a non-zero byte above the low 32.
    /// </summary>
    /// <param name="source">The little-endian bytes.</param>
    /// <param name="isUnsigned">Whether <paramref name="source"/> is unsigned; otherwise two's complement.</param>
    /// <param name="value">The value read, or zero on failure.</param>
    public static bool TryReadLittleEndian(ReadOnlySpan<byte> source, bool isUnsigned, out UInt256 value)
    {
        value = default;

        if (isUnsigned is false && source.Length > 0 && (source[^1] & 0x80) is not 0)
            return false;

        if (source.Length > Size)
        {
            if (source[Size..].ContainsAnyExcept((byte)0))
                return false;

            source = source[..Size];
        }

        Span<byte> Buffer = stackalloc byte[Size];

        Buffer.Clear();

        source.CopyTo(Buffer);

        Buffer.Reverse();

        value = new UInt256(Buffer);

        return true;
    }

    private int CountSetBits()
        => BitOperations.PopCount(Limb0)
           + BitOperations.PopCount(Limb1)
           + BitOperations.PopCount(Limb2)
           + BitOperations.PopCount(Limb3);

    // ───────────────────────────── Number base ─────────────────────────────

    static UInt256 IAdditiveIdentity<UInt256, UInt256>.AdditiveIdentity => Zero;

    static UInt256 IMultiplicativeIdentity<UInt256, UInt256>.MultiplicativeIdentity => One;

    static int INumberBase<UInt256>.Radix => 2;

    static UInt256 INumberBase<UInt256>.Abs(UInt256 Value) => Value;

    static bool INumberBase<UInt256>.IsCanonical(UInt256 Value) => true;

    static bool INumberBase<UInt256>.IsComplexNumber(UInt256 Value) => false;

    static bool INumberBase<UInt256>.IsFinite(UInt256 Value) => true;

    static bool INumberBase<UInt256>.IsImaginaryNumber(UInt256 Value) => false;

    static bool INumberBase<UInt256>.IsInfinity(UInt256 Value) => false;

    static bool INumberBase<UInt256>.IsInteger(UInt256 Value) => true;

    static bool INumberBase<UInt256>.IsNaN(UInt256 Value) => false;

    static bool INumberBase<UInt256>.IsNegative(UInt256 Value) => false;

    static bool INumberBase<UInt256>.IsNegativeInfinity(UInt256 Value) => false;

    static bool INumberBase<UInt256>.IsNormal(UInt256 Value) => Value.IsZero is false;

    static bool INumberBase<UInt256>.IsPositive(UInt256 Value) => true;

    static bool INumberBase<UInt256>.IsPositiveInfinity(UInt256 Value) => false;

    static bool INumberBase<UInt256>.IsRealNumber(UInt256 Value) => true;

    static bool INumberBase<UInt256>.IsSubnormal(UInt256 Value) => false;

    static bool INumberBase<UInt256>.IsZero(UInt256 Value) => Value.IsZero;

    static UInt256 INumberBase<UInt256>.MaxMagnitude(UInt256 Left, UInt256 Right) => Max(Left, Right);

    static UInt256 INumberBase<UInt256>.MaxMagnitudeNumber(UInt256 Left, UInt256 Right) => Max(Left, Right);

    static UInt256 INumberBase<UInt256>.MinMagnitude(UInt256 Left, UInt256 Right) => Min(Left, Right);

    static UInt256 INumberBase<UInt256>.MinMagnitudeNumber(UInt256 Left, UInt256 Right) => Min(Left, Right);

    // ───────────────────────────── Generic conversions ─────────────────────────────
    //
    // Every supported conversion goes through BigInteger, which already converts to and from
    // each built-in integer type. Conversions allocate; arithmetic does not use them.

    static bool INumberBase<UInt256>.TryConvertFromChecked<TOther>(TOther Value, out UInt256 Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        Result = FromBigInteger(BigInteger.CreateChecked(Value));

        return true;
    }

    static bool INumberBase<UInt256>.TryConvertFromSaturating<TOther>(TOther Value, out UInt256 Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        var Wide = BigInteger.CreateChecked(Value);

        Result = Wide.Sign < 0
            ? Zero
            : Wide >= Modulus256
                ? MaxValue
                : FromBigInteger(Wide);

        return true;
    }

    static bool INumberBase<UInt256>.TryConvertFromTruncating<TOther>(TOther Value, out UInt256 Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        // BigInteger's bitwise AND treats a negative operand as infinite two's complement, so
        // the mask reduces any value modulo 2^256.
        Result = FromBigInteger(BigInteger.CreateChecked(Value) & (Modulus256 - BigInteger.One));

        return true;
    }

    static bool INumberBase<UInt256>.TryConvertToChecked<TOther>(UInt256 Value, out TOther Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        Result = TOther.CreateChecked(Value.ToBigInteger());

        return true;
    }

    static bool INumberBase<UInt256>.TryConvertToSaturating<TOther>(UInt256 Value, out TOther Result)
    {
        Result = default;

        if (IsConvertible<TOther>() is false)
            return false;

        Result = TOther.CreateSaturating(Value.ToBigInteger());

        return true;
    }

    static bool INumberBase<UInt256>.TryConvertToTruncating<TOther>(UInt256 Value, out TOther Result)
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
           || typeof(TOther) == typeof(BigInteger);
}
