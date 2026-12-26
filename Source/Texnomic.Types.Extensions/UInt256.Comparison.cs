namespace Texnomic.Types.Extensions;

public readonly partial struct UInt256
{
    /// <summary>Whether two values are equal.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator ==(UInt256 Left, UInt256 Right) => Left.Equals(Right);

    /// <summary>Whether two values differ.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator !=(UInt256 Left, UInt256 Right) => Left.Equals(Right) is false;

    /// <summary>Unsigned less-than (EVM <c>LT</c>).</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator <(UInt256 Left, UInt256 Right) => Left.CompareTo(Right) < 0;

    /// <summary>Unsigned greater-than (EVM <c>GT</c>).</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator >(UInt256 Left, UInt256 Right) => Left.CompareTo(Right) > 0;

    /// <summary>Unsigned less-than-or-equal.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator <=(UInt256 Left, UInt256 Right) => Left.CompareTo(Right) <= 0;

    /// <summary>Unsigned greater-than-or-equal.</summary>
    /// <param name="Left">The first operand.</param>
    /// <param name="Right">The second operand.</param>
    public static bool operator >=(UInt256 Left, UInt256 Right) => Left.CompareTo(Right) >= 0;

    /// <summary>Whether this value equals <paramref name="other"/>.</summary>
    /// <param name="other">The value to compare with.</param>
    public bool Equals(UInt256 other)
        => Limb0 == other.Limb0
           && Limb1 == other.Limb1
           && Limb2 == other.Limb2
           && Limb3 == other.Limb3;

    /// <summary>Whether <paramref name="obj"/> is a <see cref="UInt256"/> equal to this value.</summary>
    /// <param name="obj">The object to compare with.</param>
    public override bool Equals(object obj) => obj is UInt256 Value && Equals(Value);

    /// <summary>Returns a hash of the four limbs.</summary>
    public override int GetHashCode() => HashCode.Combine(Limb0, Limb1, Limb2, Limb3);

    /// <summary>
    /// Compares as unsigned integers: negative when this value is smaller than
    /// <paramref name="other"/>, zero when equal, positive when larger.
    /// </summary>
    /// <param name="other">The value to compare with.</param>
    public int CompareTo(UInt256 other)
        => Limb3 != other.Limb3
            ? Limb3.CompareTo(other.Limb3)
            : Limb2 != other.Limb2
                ? Limb2.CompareTo(other.Limb2)
                : Limb1 != other.Limb1
                    ? Limb1.CompareTo(other.Limb1)
                    : Limb0.CompareTo(other.Limb0);

    /// <summary>Compares with a boxed <see cref="UInt256"/>. <c>null</c> sorts first.</summary>
    /// <param name="obj">A boxed <see cref="UInt256"/> or <c>null</c>.</param>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is not a <see cref="UInt256"/>.</exception>
    public int CompareTo(object obj)
        => obj switch
        {
            null => 1,
            UInt256 Value => CompareTo(Value),
            _ => throw new ArgumentException($"The Object Must Be A {nameof(UInt256)}.", nameof(obj)),
        };
}
