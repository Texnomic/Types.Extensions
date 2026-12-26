namespace Texnomic.Types.Extensions;

public readonly partial struct UInt256
{
    /// <summary>
    /// Returns the same 256 bits as a signed two's complement integer, at no cost: a word with
    /// <see cref="IsSignBitSet"/> is negative. <see cref="Int256.AsUnsigned"/> goes back.
    /// </summary>
    public Int256 AsSigned() => new(this);

    /// <summary>
    /// EVM <c>SDIV</c>: two's complement signed division, truncating toward zero. A zero divisor
    /// gives zero, and -2^255 divided by -1 gives -2^255 (the one quotient that does not fit).
    /// </summary>
    /// <param name="Left">The dividend, read as two's complement.</param>
    /// <param name="Right">The divisor, read as two's complement.</param>
    public static UInt256 SignedDivide(UInt256 Left, UInt256 Right)
    {
        unchecked
        {
            if (Right.IsZero)
                return Zero;

            // The magnitude of -2^255 is 2^255, which the unsigned division handles as it stands;
            // dividing it by 1 and leaving the sign alone yields -2^255 again.
            DivideRemainder(Magnitude(Left), Magnitude(Right), out var Quotient, out _);

            return Left.IsSignBitSet == Right.IsSignBitSet
                ? Quotient
                : -Quotient;
        }
    }

    /// <summary>
    /// EVM <c>SMOD</c>: two's complement signed remainder. The result takes the sign of the
    /// dividend, and a zero divisor gives zero.
    /// </summary>
    /// <param name="Left">The dividend, read as two's complement.</param>
    /// <param name="Right">The divisor, read as two's complement.</param>
    public static UInt256 SignedMod(UInt256 Left, UInt256 Right)
    {
        unchecked
        {
            if (Right.IsZero)
                return Zero;

            DivideRemainder(Magnitude(Left), Magnitude(Right), out _, out var Remainder);

            return Left.IsSignBitSet
                ? -Remainder
                : Remainder;
        }
    }

    /// <summary>
    /// EVM <c>SIGNEXTEND</c>: treats <paramref name="Value"/> as a signed integer of
    /// <paramref name="ByteIndex"/> + 1 bytes and extends its sign bit through bit 255. An index
    /// of 31 or more returns the value unchanged.
    /// </summary>
    /// <remarks>
    /// This is the only signature: the index first, as on the EVM stack, and typed as an int,
    /// so a call with its arguments swapped does not compile.
    /// </remarks>
    /// <param name="ByteIndex">The position of the byte that holds the sign bit, counted from the least significant byte. Pass a word popped from the stack through <see cref="ToInt32Saturating"/>.</param>
    /// <param name="Value">The value to extend.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="ByteIndex"/> is negative.</exception>
    public static UInt256 SignExtend(int ByteIndex, UInt256 Value)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(ByteIndex);

        if (ByteIndex >= Size - 1)
            return Value;

        unchecked
        {
            var SignBit = (ByteIndex * 8) + 7;

            // Ones at and below the sign bit; SignBit is at most 247, so the shift stays in range.
            var Mask = ShiftLeftCore(One, SignBit + 1) - One;

            return Value.TestBit(SignBit)
                ? Value | ~Mask
                : Value & Mask;
        }
    }

    /// <summary>EVM <c>SLT</c>: whether <paramref name="Left"/> is less than <paramref name="Right"/> as two's complement signed integers.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool SignedLessThan(UInt256 Left, UInt256 Right)
        => Left.IsSignBitSet == Right.IsSignBitSet
            ? Left < Right
            : Left.IsSignBitSet;

    /// <summary>EVM <c>SGT</c>: whether <paramref name="Left"/> is greater than <paramref name="Right"/> as two's complement signed integers.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool SignedGreaterThan(UInt256 Left, UInt256 Right) => SignedLessThan(Right, Left);

    private static UInt256 Magnitude(UInt256 Value)
        => Value.IsSignBitSet
            ? unchecked(-Value)
            : Value;
}
