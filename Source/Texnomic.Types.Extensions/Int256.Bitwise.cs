namespace Texnomic.Types.Extensions;

public readonly partial struct Int256
{
    // ───────────────────────────── Bitwise ─────────────────────────────

    /// <summary>Bitwise AND.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static Int256 operator &(Int256 Left, Int256 Right) => new(Left.Bits & Right.Bits);

    /// <summary>Bitwise OR.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static Int256 operator |(Int256 Left, Int256 Right) => new(Left.Bits | Right.Bits);

    /// <summary>Bitwise exclusive OR.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static Int256 operator ^(Int256 Left, Int256 Right) => new(Left.Bits ^ Right.Bits);

    /// <summary>Bitwise complement: <c>~Value</c> is <c>-Value - 1</c>.</summary>
    /// <param name="Value">The operand.</param>
    public static Int256 operator ~(Int256 Value) => new(~Value.Bits);

    /// <summary>
    /// Shifts left. The count is masked to the range 0 to 255, as on every fixed-width .NET
    /// integer. For the EVM <c>SHL</c>, whose count saturates, shift the unsigned reading:
    /// <c>UInt256.ShiftLeft(Count, Value.AsUnsigned()).AsSigned()</c>.
    /// </summary>
    /// <param name="Value">The value to shift.</param>
    /// <param name="ShiftAmount">The number of bits; only its low 8 bits are used.</param>
    public static Int256 operator <<(Int256 Value, int ShiftAmount) => new(Value.Bits << ShiftAmount);

    /// <summary>
    /// Shifts right, filling with the sign bit (arithmetic shift). The count is masked to the
    /// range 0 to 255. For the EVM <c>SAR</c>, whose count saturates, shift the unsigned
    /// reading: <c>UInt256.ShiftRightArithmetic(Count, Value.AsUnsigned()).AsSigned()</c>.
    /// </summary>
    /// <param name="Value">The value to shift.</param>
    /// <param name="ShiftAmount">The number of bits; only its low 8 bits are used.</param>
    public static Int256 operator >>(Int256 Value, int ShiftAmount)
        => new(UInt256.ShiftRightArithmetic(ShiftAmount & (BitCount - 1), Value.Bits));

    /// <summary>
    /// Shifts right, filling with zeros (logical shift). The count is masked to the range 0 to 255.
    /// </summary>
    /// <param name="Value">The value to shift.</param>
    /// <param name="ShiftAmount">The number of bits; only its low 8 bits are used.</param>
    public static Int256 operator >>>(Int256 Value, int ShiftAmount) => new(Value.Bits >>> ShiftAmount);

    // ───────────────────────────── Comparison ─────────────────────────────

    /// <summary>Whether two values are equal.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator ==(Int256 Left, Int256 Right) => Left.Equals(Right);

    /// <summary>Whether two values differ.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator !=(Int256 Left, Int256 Right) => Left.Equals(Right) is false;

    /// <summary>Signed less-than, as EVM <c>SLT</c>.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator <(Int256 Left, Int256 Right) => Left.CompareTo(Right) < 0;

    /// <summary>Signed greater-than, as EVM <c>SGT</c>.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator >(Int256 Left, Int256 Right) => Left.CompareTo(Right) > 0;

    /// <summary>Signed less-than-or-equal.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator <=(Int256 Left, Int256 Right) => Left.CompareTo(Right) <= 0;

    /// <summary>Signed greater-than-or-equal.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator >=(Int256 Left, Int256 Right) => Left.CompareTo(Right) >= 0;

    /// <summary>Whether this value equals <paramref name="other"/>.</summary>
    /// <param name="other">The value to compare with.</param>
    public bool Equals(Int256 other) => Bits.Equals(other.Bits);

    /// <summary>Whether <paramref name="obj"/> is an <see cref="Int256"/> equal to this value.</summary>
    /// <param name="obj">The object to compare with.</param>
    public override bool Equals(object obj) => obj is Int256 Value && Equals(Value);

    /// <summary>Returns a hash of the four limbs.</summary>
    public override int GetHashCode() => Bits.GetHashCode();

    /// <summary>
    /// Compares as signed integers: negative when this value is smaller than
    /// <paramref name="other"/>, zero when equal, positive when larger.
    /// </summary>
    /// <param name="other">The value to compare with.</param>
    public int CompareTo(Int256 other)
        => IsNegative == other.IsNegative
            ? Bits.CompareTo(other.Bits)
            : IsNegative
                ? -1
                : 1;

    /// <summary>Compares with a boxed <see cref="Int256"/>. <c>null</c> sorts first.</summary>
    /// <param name="obj">A boxed <see cref="Int256"/> or <c>null</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not an <see cref="Int256"/>.</exception>
    public int CompareTo(object obj)
        => obj switch
        {
            null => 1,
            Int256 Value => CompareTo(Value),
            _ => throw new ArgumentException($"The Object Must Be An {nameof(Int256)}.", nameof(obj)),
        };
}
