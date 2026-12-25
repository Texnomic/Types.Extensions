namespace Texnomic.Types.Extensions;

public readonly partial struct UInt256
{
    // ───────────────────────────── Operators ─────────────────────────────

    /// <summary>Adds two values, wrapping modulo 2^256.</summary>
    /// <param name="Left">The first addend.</param>
    /// <param name="Right">The second addend.</param>
    public static UInt256 operator +(UInt256 Left, UInt256 Right) => AddWithCarry(Left, Right, out _);

    /// <summary>Subtracts <paramref name="Right"/> from <paramref name="Left"/>, wrapping modulo 2^256.</summary>
    /// <param name="Left">The minuend.</param>
    /// <param name="Right">The subtrahend.</param>
    public static UInt256 operator -(UInt256 Left, UInt256 Right)
    {
        var Borrow = 0UL;

        var Result0 = SubtractLimb(Left.Limb0, Right.Limb0, ref Borrow);

        var Result1 = SubtractLimb(Left.Limb1, Right.Limb1, ref Borrow);

        var Result2 = SubtractLimb(Left.Limb2, Right.Limb2, ref Borrow);

        var Result3 = SubtractLimb(Left.Limb3, Right.Limb3, ref Borrow);

        return new UInt256(Result0, Result1, Result2, Result3);
    }

    /// <summary>Multiplies two values, keeping the low 256 bits of the product.</summary>
    /// <param name="Left">The multiplicand.</param>
    /// <param name="Right">The multiplier.</param>
    public static UInt256 operator *(UInt256 Left, UInt256 Right)
    {
        unchecked
        {
            // Schoolbook rows, cut off at the fourth limb: anything at or above 2^256 is dropped.
            var Carry = 0UL;

            var Result0 = MultiplyAdd(Left.Limb0, Right.Limb0, 0, ref Carry);

            var Result1 = MultiplyAdd(Left.Limb1, Right.Limb0, 0, ref Carry);

            var Result2 = MultiplyAdd(Left.Limb2, Right.Limb0, 0, ref Carry);

            var Result3 = (Left.Limb3 * Right.Limb0) + Carry;

            Carry = 0;

            Result1 = MultiplyAdd(Left.Limb0, Right.Limb1, Result1, ref Carry);

            Result2 = MultiplyAdd(Left.Limb1, Right.Limb1, Result2, ref Carry);

            Result3 += (Left.Limb2 * Right.Limb1) + Carry;

            Carry = 0;

            Result2 = MultiplyAdd(Left.Limb0, Right.Limb2, Result2, ref Carry);

            Result3 += (Left.Limb1 * Right.Limb2) + Carry;

            Result3 += Left.Limb0 * Right.Limb3;

            return new UInt256(Result0, Result1, Result2, Result3);
        }
    }

    /// <summary>Divides <paramref name="Left"/> by <paramref name="Right"/>, rounding toward zero.</summary>
    /// <param name="Left">The dividend.</param>
    /// <param name="Right">The divisor.</param>
    /// <exception cref="DivideByZeroException"><paramref name="Right"/> is zero. Use <see cref="Divide"/> for the EVM rule.</exception>
    public static UInt256 operator /(UInt256 Left, UInt256 Right)
    {
        if (Right.IsZero)
            throw new DivideByZeroException();

        DivideRemainder(Left, Right, out var Quotient, out _);

        return Quotient;
    }

    /// <summary>Returns the remainder of <paramref name="Left"/> divided by <paramref name="Right"/>.</summary>
    /// <param name="Left">The dividend.</param>
    /// <param name="Right">The divisor.</param>
    /// <exception cref="DivideByZeroException"><paramref name="Right"/> is zero. Use <see cref="Mod"/> for the EVM rule.</exception>
    public static UInt256 operator %(UInt256 Left, UInt256 Right)
    {
        if (Right.IsZero)
            throw new DivideByZeroException();

        DivideRemainder(Left, Right, out _, out var Remainder);

        return Remainder;
    }

    /// <summary>Returns the value unchanged.</summary>
    /// <param name="Value">The operand.</param>
    public static UInt256 operator +(UInt256 Value) => Value;

    /// <summary>Returns the two's complement negation, 2^256 - <paramref name="Value"/> modulo 2^256.</summary>
    /// <param name="Value">The operand.</param>
    public static UInt256 operator -(UInt256 Value) => unchecked(~Value + One);

    /// <summary>Adds one, wrapping from the largest value to zero.</summary>
    /// <param name="Value">The operand.</param>
    public static UInt256 operator ++(UInt256 Value) => unchecked(Value + One);

    /// <summary>Subtracts one, wrapping from zero to the largest value.</summary>
    /// <param name="Value">The operand.</param>
    public static UInt256 operator --(UInt256 Value) => unchecked(Value - One);

    // ───────────────────────────── Checked operators ─────────────────────────────

    /// <summary>Adds two values in a <c>checked</c> context.</summary>
    /// <param name="Left">The first addend.</param>
    /// <param name="Right">The second addend.</param>
    /// <exception cref="OverflowException">The sum is 2^256 or more.</exception>
    public static UInt256 operator checked +(UInt256 Left, UInt256 Right)
    {
        var Sum = AddWithCarry(Left, Right, out var Carry);

        if (Carry is not 0)
            throw new OverflowException($"The Sum Does Not Fit In A {nameof(UInt256)}.");

        return Sum;
    }

    /// <summary>Subtracts <paramref name="Right"/> from <paramref name="Left"/> in a <c>checked</c> context.</summary>
    /// <param name="Left">The minuend.</param>
    /// <param name="Right">The subtrahend.</param>
    /// <exception cref="OverflowException"><paramref name="Right"/> is larger than <paramref name="Left"/>.</exception>
    public static UInt256 operator checked -(UInt256 Left, UInt256 Right)
    {
        if (Left < Right)
            throw new OverflowException($"The Difference Does Not Fit In A {nameof(UInt256)}.");

        return unchecked(Left - Right);
    }

    /// <summary>Multiplies two values in a <c>checked</c> context.</summary>
    /// <param name="Left">The multiplicand.</param>
    /// <param name="Right">The multiplier.</param>
    /// <exception cref="OverflowException">The product is 2^256 or more.</exception>
    public static UInt256 operator checked *(UInt256 Left, UInt256 Right)
    {
        Span<ulong> Product = stackalloc ulong[8];

        MultiplyFull(Left, Right, Product);

        if ((Product[4] | Product[5] | Product[6] | Product[7]) is not 0)
            throw new OverflowException($"The Product Does Not Fit In A {nameof(UInt256)}.");

        return new UInt256(Product[0], Product[1], Product[2], Product[3]);
    }

    /// <summary>Negates a value in a <c>checked</c> context. Only zero has a negation that fits.</summary>
    /// <param name="Value">The operand.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is not zero.</exception>
    public static UInt256 operator checked -(UInt256 Value)
    {
        if (Value.IsZero is false)
            throw new OverflowException($"The Negation Does Not Fit In A {nameof(UInt256)}.");

        return Value;
    }

    /// <summary>Adds one in a <c>checked</c> context.</summary>
    /// <param name="Value">The operand.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is the largest value.</exception>
    public static UInt256 operator checked ++(UInt256 Value) => checked(Value + One);

    /// <summary>Subtracts one in a <c>checked</c> context.</summary>
    /// <param name="Value">The operand.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is zero.</exception>
    public static UInt256 operator checked --(UInt256 Value) => checked(Value - One);

    // ───────────────────────────── Named arithmetic ─────────────────────────────

    /// <summary>EVM <c>ADD</c>: adds two values, wrapping modulo 2^256.</summary>
    /// <param name="Left">The first addend.</param>
    /// <param name="Right">The second addend.</param>
    public static UInt256 Add(UInt256 Left, UInt256 Right) => unchecked(Left + Right);

    /// <summary>EVM <c>SUB</c>: subtracts <paramref name="Right"/> from <paramref name="Left"/>, wrapping modulo 2^256.</summary>
    /// <param name="Left">The minuend.</param>
    /// <param name="Right">The subtrahend.</param>
    public static UInt256 Subtract(UInt256 Left, UInt256 Right) => unchecked(Left - Right);

    /// <summary>EVM <c>MUL</c>: multiplies two values, keeping the low 256 bits of the product.</summary>
    /// <param name="Left">The multiplicand.</param>
    /// <param name="Right">The multiplier.</param>
    public static UInt256 Multiply(UInt256 Left, UInt256 Right) => unchecked(Left * Right);

    /// <summary>
    /// EVM <c>DIV</c>: unsigned division rounding toward zero. A zero divisor gives zero instead
    /// of throwing, which is where this differs from the <c>/</c> operator.
    /// </summary>
    /// <param name="Left">The dividend.</param>
    /// <param name="Right">The divisor.</param>
    public static UInt256 Divide(UInt256 Left, UInt256 Right)
    {
        if (Right.IsZero)
            return Zero;

        DivideRemainder(Left, Right, out var Quotient, out _);

        return Quotient;
    }

    /// <summary>
    /// EVM <c>MOD</c>: unsigned remainder. A zero divisor gives zero instead of throwing, which
    /// is where this differs from the <c>%</c> operator.
    /// </summary>
    /// <param name="Left">The dividend.</param>
    /// <param name="Right">The divisor.</param>
    public static UInt256 Mod(UInt256 Left, UInt256 Right)
    {
        if (Right.IsZero)
            return Zero;

        DivideRemainder(Left, Right, out _, out var Remainder);

        return Remainder;
    }

    /// <summary>Divides and returns both quotient and remainder.</summary>
    /// <param name="Left">The dividend.</param>
    /// <param name="Right">The divisor.</param>
    /// <exception cref="DivideByZeroException"><paramref name="Right"/> is zero.</exception>
    public static (UInt256 Quotient, UInt256 Remainder) DivRem(UInt256 Left, UInt256 Right)
    {
        if (Right.IsZero)
            throw new DivideByZeroException();

        DivideRemainder(Left, Right, out var Quotient, out var Remainder);

        return (Quotient, Remainder);
    }

    /// <summary>
    /// EVM <c>EXP</c>: raises <paramref name="Base"/> to <paramref name="Exponent"/> by
    /// square-and-multiply, wrapping modulo 2^256. Any value to the power zero is one,
    /// zero included.
    /// </summary>
    /// <param name="Base">The base.</param>
    /// <param name="Exponent">The exponent.</param>
    public static UInt256 Exp(UInt256 Base, UInt256 Exponent)
    {
        unchecked
        {
            var Result = One;

            var BitLength = BitCount - Exponent.CountLeadingZeros();

            for (var Index = 0; Index < BitLength; Index++)
            {
                if (Exponent.TestBit(Index))
                    Result *= Base;

                Base *= Base;
            }

            return Result;
        }
    }

    /// <summary>
    /// EVM <c>ADDMOD</c>: (<paramref name="Left"/> + <paramref name="Right"/>) modulo
    /// <paramref name="Modulus"/>, computed on the full 257-bit sum. A zero modulus gives zero.
    /// </summary>
    /// <param name="Left">The first addend.</param>
    /// <param name="Right">The second addend.</param>
    /// <param name="Modulus">The modulus.</param>
    public static UInt256 AddMod(UInt256 Left, UInt256 Right, UInt256 Modulus)
    {
        if (Modulus.IsZero)
            return Zero;

        var Sum = AddWithCarry(Left, Right, out var Carry);

        if (Carry is 0)
            return Mod(Sum, Modulus);

        Span<uint> Numerator = stackalloc uint[WordCount + 1];

        Span<uint> Denominator = stackalloc uint[WordCount];

        Span<uint> Quotient = stackalloc uint[WordCount + 1];

        Span<uint> Remainder = stackalloc uint[WordCount];

        Sum.CopyWordsTo(Numerator);

        Numerator[WordCount] = 1;

        Modulus.CopyWordsTo(Denominator);

        DivideWords(Numerator, Denominator, Quotient, Remainder);

        return FromWords(Remainder);
    }

    /// <summary>
    /// EVM <c>MULMOD</c>: (<paramref name="Left"/> * <paramref name="Right"/>) modulo
    /// <paramref name="Modulus"/>, computed on the full 512-bit product. A zero modulus gives zero.
    /// </summary>
    /// <param name="Left">The multiplicand.</param>
    /// <param name="Right">The multiplier.</param>
    /// <param name="Modulus">The modulus.</param>
    public static UInt256 MulMod(UInt256 Left, UInt256 Right, UInt256 Modulus)
    {
        unchecked
        {
            if (Modulus.IsZero)
                return Zero;

            Span<ulong> Product = stackalloc ulong[8];

            MultiplyFull(Left, Right, Product);

            if ((Product[4] | Product[5] | Product[6] | Product[7]) is 0)
                return Mod(new UInt256(Product[0], Product[1], Product[2], Product[3]), Modulus);

            Span<uint> Numerator = stackalloc uint[WordCount * 2];

            Span<uint> Denominator = stackalloc uint[WordCount];

            Span<uint> Quotient = stackalloc uint[WordCount * 2];

            Span<uint> Remainder = stackalloc uint[WordCount];

            for (var Index = 0; Index < Product.Length; Index++)
            {
                Numerator[Index * 2] = (uint)Product[Index];
                Numerator[(Index * 2) + 1] = (uint)(Product[Index] >> 32);
            }

            Modulus.CopyWordsTo(Denominator);

            DivideWords(Numerator, Denominator, Quotient, Remainder);

            return FromWords(Remainder);
        }
    }

    /// <summary>Returns the two's complement negation, 2^256 - <paramref name="Value"/> modulo 2^256.</summary>
    /// <param name="Value">The operand.</param>
    public static UInt256 Negate(UInt256 Value) => unchecked(-Value);

    // ───────────────────────────── Limb primitives ─────────────────────────────

    private static UInt256 AddWithCarry(UInt256 Left, UInt256 Right, out ulong Carry)
    {
        Carry = 0;

        var Result0 = AddLimb(Left.Limb0, Right.Limb0, ref Carry);

        var Result1 = AddLimb(Left.Limb1, Right.Limb1, ref Carry);

        var Result2 = AddLimb(Left.Limb2, Right.Limb2, ref Carry);

        var Result3 = AddLimb(Left.Limb3, Right.Limb3, ref Carry);

        return new UInt256(Result0, Result1, Result2, Result3);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong AddLimb(ulong Left, ulong Right, ref ulong Carry)
    {
        unchecked
        {
            var Sum = Left + Right;

            var CarryOut = Sum < Left ? 1UL : 0UL;

            var Result = Sum + Carry;

            Carry = CarryOut | (Result < Sum ? 1UL : 0UL);

            return Result;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong SubtractLimb(ulong Left, ulong Right, ref ulong Borrow)
    {
        unchecked
        {
            var Difference = Left - Right;

            var BorrowOut = Left < Right ? 1UL : 0UL;

            var Result = Difference - Borrow;

            Borrow = BorrowOut | (Difference < Borrow ? 1UL : 0UL);

            return Result;
        }
    }

    /// <summary>
    /// Returns the low limb of <c>Left * Right + Addend + Carry</c> and leaves the high limb in
    /// <paramref name="Carry"/>. The sum cannot overflow 128 bits.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static ulong MultiplyAdd(ulong Left, ulong Right, ulong Addend, ref ulong Carry)
    {
        unchecked
        {
            var High = Math.BigMul(Left, Right, out var Low);

            Low += Addend;
            High += Low < Addend ? 1UL : 0UL;

            Low += Carry;
            High += Low < Carry ? 1UL : 0UL;

            Carry = High;

            return Low;
        }
    }

    private static void MultiplyFull(UInt256 Left, UInt256 Right, Span<ulong> Product)
    {
        Product.Clear();

        for (var RightIndex = 0; RightIndex < 4; RightIndex++)
        {
            var Multiplier = Right.GetLimb(RightIndex);
            var Carry = 0UL;

            for (var LeftIndex = 0; LeftIndex < 4; LeftIndex++)
                Product[LeftIndex + RightIndex] = MultiplyAdd(Left.GetLimb(LeftIndex), Multiplier, Product[LeftIndex + RightIndex], ref Carry);

            Product[RightIndex + 4] = Carry;
        }
    }
}
