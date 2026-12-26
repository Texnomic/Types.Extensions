namespace Texnomic.Types.Extensions;

public readonly partial struct Int256
{
    // ───────────────────────────── Operators ─────────────────────────────
    //
    // Every wrapping path is in an explicit unchecked context, so the result does not depend
    // on how the library or its caller is compiled. The checked operators decide overflow by
    // their own sign logic.

    /// <summary>Adds two values, wrapping on overflow.</summary>
    /// <param name="Left">The first addend.</param>
    /// <param name="Right">The second addend.</param>
    public static Int256 operator +(Int256 Left, Int256 Right) => new(unchecked(Left.Bits + Right.Bits));

    /// <summary>Subtracts <paramref name="Right"/> from <paramref name="Left"/>, wrapping on overflow.</summary>
    /// <param name="Left">The minuend.</param>
    /// <param name="Right">The subtrahend.</param>
    public static Int256 operator -(Int256 Left, Int256 Right) => new(unchecked(Left.Bits - Right.Bits));

    /// <summary>
    /// Multiplies two values, keeping the low 256 bits of the product. The low bits of a
    /// two's complement product do not depend on the signs, so this is the unsigned multiply.
    /// </summary>
    /// <param name="Left">The first factor.</param>
    /// <param name="Right">The second factor.</param>
    public static Int256 operator *(Int256 Left, Int256 Right) => new(unchecked(Left.Bits * Right.Bits));

    /// <summary>
    /// Divides, truncating toward zero, as <c>/</c> does on <see cref="long"/> and
    /// <see cref="Int128"/>.
    /// </summary>
    /// <param name="Left">The dividend.</param>
    /// <param name="Right">The divisor.</param>
    /// <exception cref="DivideByZeroException"><paramref name="Right"/> is zero.</exception>
    /// <exception cref="OverflowException">
    /// <paramref name="Left"/> is <see cref="MinValue"/> and <paramref name="Right"/> is -1: the
    /// quotient 2^255 does not fit. The built-in signed integers throw the same exception, in
    /// any context.
    /// </exception>
    public static Int256 operator /(Int256 Left, Int256 Right)
    {
        ThrowIfNotDivisible(Left, Right);

        return new Int256(UInt256.SignedDivide(Left.Bits, Right.Bits));
    }

    /// <summary>
    /// Returns the remainder of the truncating division; it takes the sign of the dividend, as
    /// <c>%</c> does on <see cref="long"/> and <see cref="Int128"/>.
    /// </summary>
    /// <param name="Left">The dividend.</param>
    /// <param name="Right">The divisor.</param>
    /// <exception cref="DivideByZeroException"><paramref name="Right"/> is zero.</exception>
    /// <exception cref="OverflowException">
    /// <paramref name="Left"/> is <see cref="MinValue"/> and <paramref name="Right"/> is -1, as
    /// <see cref="Int128"/> throws for the same operands.
    /// </exception>
    public static Int256 operator %(Int256 Left, Int256 Right)
    {
        ThrowIfNotDivisible(Left, Right);

        return new Int256(UInt256.SignedMod(Left.Bits, Right.Bits));
    }

    /// <summary>Returns the value unchanged.</summary>
    /// <param name="Value">The operand.</param>
    public static Int256 operator +(Int256 Value) => Value;

    /// <summary>Negates the value, wrapping: the negation of <see cref="MinValue"/> is <see cref="MinValue"/>.</summary>
    /// <param name="Value">The operand.</param>
    public static Int256 operator -(Int256 Value) => new(unchecked(-Value.Bits));

    /// <summary>Adds one, wrapping from <see cref="MaxValue"/> to <see cref="MinValue"/>.</summary>
    /// <param name="Value">The operand.</param>
    public static Int256 operator ++(Int256 Value) => unchecked(Value + One);

    /// <summary>Subtracts one, wrapping from <see cref="MinValue"/> to <see cref="MaxValue"/>.</summary>
    /// <param name="Value">The operand.</param>
    public static Int256 operator --(Int256 Value) => unchecked(Value - One);

    /// <summary>Adds two values in a <c>checked</c> context.</summary>
    /// <param name="Left">The first addend.</param>
    /// <param name="Right">The second addend.</param>
    /// <exception cref="OverflowException">The sum is outside the range of the type.</exception>
    public static Int256 operator checked +(Int256 Left, Int256 Right)
    {
        var Sum = unchecked(Left + Right);

        // A sum overflows only when both addends have one sign and the result has the other.
        if (Left.IsNegative == Right.IsNegative && Sum.IsNegative != Left.IsNegative)
            throw new OverflowException($"The Sum Does Not Fit In A {nameof(Int256)}.");

        return Sum;
    }

    /// <summary>Subtracts in a <c>checked</c> context.</summary>
    /// <param name="Left">The minuend.</param>
    /// <param name="Right">The subtrahend.</param>
    /// <exception cref="OverflowException">The difference is outside the range of the type.</exception>
    public static Int256 operator checked -(Int256 Left, Int256 Right)
    {
        var Difference = unchecked(Left - Right);

        // A difference overflows only when the operands differ in sign and the result leaves the minuend's sign.
        if (Left.IsNegative != Right.IsNegative && Difference.IsNegative != Left.IsNegative)
            throw new OverflowException($"The Difference Does Not Fit In A {nameof(Int256)}.");

        return Difference;
    }

    /// <summary>Multiplies in a <c>checked</c> context.</summary>
    /// <param name="Left">The first factor.</param>
    /// <param name="Right">The second factor.</param>
    /// <exception cref="OverflowException">The product is outside the range of the type.</exception>
    public static Int256 operator checked *(Int256 Left, Int256 Right)
    {
        var Negative = Left.IsNegative != Right.IsNegative;

        UInt256 Product;

        try
        {
            // The unsigned checked multiply rejects a magnitude of 2^256 or more.
            Product = checked(Left.Magnitude * Right.Magnitude);
        }
        catch (OverflowException Error)
        {
            throw new OverflowException($"The Product Does Not Fit In A {nameof(Int256)}.", Error);
        }

        // A negative product may reach 2^255 in magnitude; any other stops one short.
        var Limit = Negative
            ? MinValue.Bits
            : MaxValue.Bits;

        if (Product > Limit)
            throw new OverflowException($"The Product Does Not Fit In A {nameof(Int256)}.");

        return Negative
            ? new Int256(unchecked(-Product))
            : new Int256(Product);
    }

    /// <summary>Negates in a <c>checked</c> context.</summary>
    /// <param name="Value">The operand.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is <see cref="MinValue"/>.</exception>
    public static Int256 operator checked -(Int256 Value)
        => Value == MinValue
            ? throw new OverflowException($"The Negation Does Not Fit In A {nameof(Int256)}.")
            : unchecked(-Value);

    /// <summary>Adds one in a <c>checked</c> context.</summary>
    /// <param name="Value">The operand.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is <see cref="MaxValue"/>.</exception>
    public static Int256 operator checked ++(Int256 Value) => checked(Value + One);

    /// <summary>Subtracts one in a <c>checked</c> context.</summary>
    /// <param name="Value">The operand.</param>
    /// <exception cref="OverflowException"><paramref name="Value"/> is <see cref="MinValue"/>.</exception>
    public static Int256 operator checked --(Int256 Value) => checked(Value - One);

    // ───────────────────────────── EVM semantics ─────────────────────────────

    /// <summary>EVM <c>ADD</c> on a signed reading: adds and wraps, in any context.</summary>
    /// <param name="Left">The first addend.</param>
    /// <param name="Right">The second addend.</param>
    public static Int256 Add(Int256 Left, Int256 Right) => unchecked(Left + Right);

    /// <summary>EVM <c>SUB</c> on a signed reading: subtracts and wraps, in any context.</summary>
    /// <param name="Left">The minuend.</param>
    /// <param name="Right">The subtrahend.</param>
    public static Int256 Subtract(Int256 Left, Int256 Right) => unchecked(Left - Right);

    /// <summary>EVM <c>MUL</c> on a signed reading: multiplies and wraps, in any context.</summary>
    /// <param name="Left">The first factor.</param>
    /// <param name="Right">The second factor.</param>
    public static Int256 Multiply(Int256 Left, Int256 Right) => unchecked(Left * Right);

    /// <summary>Negates and wraps, in any context: the negation of <see cref="MinValue"/> is <see cref="MinValue"/>.</summary>
    /// <param name="Value">The operand.</param>
    public static Int256 Negate(Int256 Value) => unchecked(-Value);

    /// <summary>
    /// EVM <c>SDIV</c>: divides, truncating toward zero, and never throws. A zero divisor gives
    /// zero, and <see cref="MinValue"/> divided by -1 gives <see cref="MinValue"/>.
    /// </summary>
    /// <param name="Left">The dividend.</param>
    /// <param name="Right">The divisor.</param>
    public static Int256 Divide(Int256 Left, Int256 Right) => new(UInt256.SignedDivide(Left.Bits, Right.Bits));

    /// <summary>
    /// EVM <c>SMOD</c>: the remainder of the truncating division, with the sign of the
    /// dividend; never throws. A zero divisor gives zero.
    /// </summary>
    /// <param name="Left">The dividend.</param>
    /// <param name="Right">The divisor.</param>
    public static Int256 Mod(Int256 Left, Int256 Right) => new(UInt256.SignedMod(Left.Bits, Right.Bits));

    /// <summary>Returns the absolute value.</summary>
    /// <param name="Value">The operand.</param>
    /// <exception cref="OverflowException">
    /// <paramref name="Value"/> is <see cref="MinValue"/>, whose magnitude does not fit, as
    /// <see cref="Int128.Abs"/> throws for its own smallest value.
    /// </exception>
    public static Int256 Abs(Int256 Value)
        => Value.IsNegative
            ? checked(-Value)
            : Value;

    private static void ThrowIfNotDivisible(Int256 Left, Int256 Right)
    {
        if (Right.IsZero)
            throw new DivideByZeroException();

        if (Left == MinValue && Right == NegativeOne)
            throw new OverflowException($"The Quotient Does Not Fit In A {nameof(Int256)}.");
    }
}
