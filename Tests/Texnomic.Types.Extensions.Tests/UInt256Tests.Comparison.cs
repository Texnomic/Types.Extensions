namespace Texnomic.Types.Extensions.Tests;

public sealed partial class UInt256Tests
{
    [Theory(DisplayName = "Comparison Operators Order Values As Unsigned Integers.")]
    [MemberData(nameof(EdgePairs))]
    public void UnsignedComparison(string Left, string Right)
    {
        // Arrange
        var Order = Number(Left).CompareTo(Number(Right));

        // Assert
        Assert.Equal(Order < 0, Word(Left) < Word(Right));

        Assert.Equal(Order > 0, Word(Left) > Word(Right));

        Assert.Equal(Order <= 0, Word(Left) <= Word(Right));

        Assert.Equal(Order >= 0, Word(Left) >= Word(Right));

        Assert.Equal(Order is 0, Word(Left) == Word(Right));

        Assert.Equal(Order is not 0, Word(Left) != Word(Right));

        Assert.Equal(Order, Math.Sign(Word(Left).CompareTo(Word(Right))));

        Assert.Equal(Order is 0, Word(Left).Equals(Word(Right)));
    }

    [Theory(DisplayName = "Equal Values Have Equal Hash Codes.")]
    [MemberData(nameof(Edges))]
    public void HashCodeConsistent(string Value)
    {
        // Arrange: two instances built by different routes.
        var FromBigInteger = Word(Value);

        var FromBytes = new UInt256(Number(Value).ToByteArray(isUnsigned: true, isBigEndian: true));

        // Assert
        Assert.Equal(FromBigInteger.GetHashCode(), FromBytes.GetHashCode());
    }

    [Fact(DisplayName = "IsZero Is True Only For Zero.")]
    public void IsZeroOnlyZero()
    {
        // Assert
        Assert.True(UInt256.Zero.IsZero);

        Assert.All(EdgeValues[1..], Value => Assert.False(Word(Value).IsZero));
    }

    [Fact(DisplayName = "A High Limb Alone Decides The Order.")]
    public void HighLimbDecides()
    {
        // Arrange: 2^192 against 2^192 - 1, which differ in every limb.
        var Larger = new UInt256(0, 0, 0, 1);

        var Smaller = new UInt256(ulong.MaxValue, ulong.MaxValue, ulong.MaxValue, 0);

        // Assert
        Assert.True(Larger > Smaller);

        Assert.True(Smaller < Larger);
    }

    [Fact(DisplayName = "Boxed Comparison Sorts Null First And Rejects Other Types.")]
    public void BoxedComparison()
    {
        // Arrange: a boxed ulong is a different type, even though a bare ulong converts.
        object Boxed = UInt256.One;

        object Other = 1UL;

        // Assert
        Assert.Equal(1, UInt256.One.CompareTo(null));

        Assert.Equal(0, UInt256.One.CompareTo(Boxed));

        Assert.True(UInt256.One.Equals(Boxed));

        Assert.False(UInt256.One.Equals(Other));

        Assert.Throws<ArgumentException>(() => UInt256.One.CompareTo(Other));
    }

    [Fact(DisplayName = "Max And Min Pick By Unsigned Order.")]
    public void MaxMin()
    {
        // Arrange
        var MinusOne = UInt256.MaxValue;

        // Assert
        Assert.Equal(MinusOne, UInt256.Max(MinusOne, UInt256.One));

        Assert.Equal(UInt256.One, UInt256.Min(MinusOne, UInt256.One));
    }
}
