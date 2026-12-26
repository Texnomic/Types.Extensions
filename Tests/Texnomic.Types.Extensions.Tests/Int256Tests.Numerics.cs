namespace Texnomic.Types.Extensions.Tests;

public sealed partial class Int256Tests
{
    [Fact(DisplayName = "The Generic Math Constants And Identities Are Those Of A Signed Binary Integer.")]
    public void GenericConstants()
    {
        Assert.Equal(Int256.Zero, Zero<Int256>());

        Assert.Equal(Int256.One, One<Int256>());

        Assert.Equal(Int256.NegativeOne, NegativeOne<Int256>());

        Assert.Equal(Int256.MinValue, MinValue<Int256>());

        Assert.Equal(Int256.MaxValue, MaxValue<Int256>());

        Assert.Equal(Int256.Zero, AdditiveIdentity<Int256>());

        Assert.Equal(Int256.One, MultiplicativeIdentity<Int256>());

        Assert.Equal(2, Radix<Int256>());

        Assert.Equal(Int256.NegativeOne, AllBitsSet<Int256>());
    }

    [Fact(DisplayName = "Sign, IsNegative, IsZero And The Number Classification Follow The Value.")]
    public void Classification()
    {
        foreach (var Number in Edges)
        {
            // Arrange
            var Value = Make(Number);

            // Assert
            Assert.Equal(Number.Sign, Value.Sign);

            Assert.Equal(Number.Sign, SignOf(Value));

            Assert.Equal(Number.Sign < 0, Value.IsNegative);

            Assert.Equal(Number.IsZero, Value.IsZero);

            Assert.Equal(Number.Sign < 0, IsNegative(Value));

            Assert.Equal(Number.Sign >= 0, IsPositive(Value));

            Assert.Equal(Number.IsEven, Int256.IsEvenInteger(Value));

            Assert.Equal(Number.IsEven is false, Int256.IsOddInteger(Value));

            Assert.Equal(Number.Sign > 0 && Number.IsPowerOfTwo, Int256.IsPow2(Value));
        }
    }

    [Fact(DisplayName = "Bit Counts Read The Two's Complement Encoding.")]
    public void BitCounts()
    {
        Assert.Equal((Int256)256, Int256.PopCount(Int256.NegativeOne));

        Assert.Equal((Int256)1, Int256.PopCount(Int256.MinValue));

        Assert.Equal((Int256)255, Int256.PopCount(Int256.MaxValue));

        Assert.Equal((Int256)0, Int256.LeadingZeroCount(Int256.NegativeOne));

        Assert.Equal((Int256)256, Int256.LeadingZeroCount(Int256.Zero));

        Assert.Equal((Int256)1, Int256.LeadingZeroCount(Int256.MaxValue));

        Assert.Equal((Int256)256, Int256.TrailingZeroCount(Int256.Zero));

        Assert.Equal((Int256)255, Int256.TrailingZeroCount(Int256.MinValue));

        Assert.Equal((Int256)0, Int256.Log2(Int256.Zero));

        Assert.Equal((Int256)0, Int256.Log2(Int256.One));

        Assert.Equal((Int256)254, Int256.Log2(Int256.MaxValue));

        Assert.Throws<ArgumentOutOfRangeException>(() => Int256.Log2(Int256.NegativeOne));
    }

    [Fact(DisplayName = "GetShortestBitLength Counts As Int128 Does For Small Values And Reaches 256 At The Smallest Value.")]
    public void ShortestBitLength()
    {
        for (var Number = -70000; Number <= 70000; Number++)
        {
            if (((Int256)Number).GetShortestBitLength() != BitLength((Int128)Number))
                Assert.Fail($"The shortest bit length of {Number} differs from Int128's.");
        }

        Assert.Equal(0, Int256.Zero.GetShortestBitLength());

        Assert.Equal(1, Int256.NegativeOne.GetShortestBitLength());

        Assert.Equal(255, Int256.MaxValue.GetShortestBitLength());

        Assert.Equal(256, Int256.MinValue.GetShortestBitLength());

        Assert.Equal(128, ((Int256)Int128.MinValue).GetShortestBitLength());

        Assert.Equal(BitLength(Int128.MinValue), ((Int256)Int128.MinValue).GetShortestBitLength());
    }

    [Fact(DisplayName = "MaxMagnitude And MinMagnitude Compare Magnitudes, With The Smallest Value As The Largest Magnitude.")]
    public void Magnitudes()
    {
        foreach (var Left in Edges)
        {
            foreach (var Right in Edges)
            {
                // Arrange: between a value and its negation, the positive one counts as larger.
                var Order = BigInteger.Abs(Left).CompareTo(BigInteger.Abs(Right));

                var Larger = Order > 0 || (Order is 0 && Left.Sign >= 0) ? Left : Right;

                var Smaller = Order < 0 || (Order is 0 && Left.Sign < 0) ? Left : Right;

                // Assert
                AssertEqual(Larger, MaxMagnitude(Make(Left), Make(Right)), $"MaxMagnitude({Left}, {Right})");

                AssertEqual(Smaller, MinMagnitude(Make(Left), Make(Right)), $"MinMagnitude({Left}, {Right})");
            }
        }

        Assert.Equal(MaxMagnitude<Int128>(-5, 5), (Int128)MaxMagnitude<Int256>(-5, 5));

        Assert.Equal(MinMagnitude<Int128>(5, -5), (Int128)MinMagnitude<Int256>(5, -5));

        Assert.Equal(MaxMagnitude(Int128.MinValue, Int128.MaxValue) == Int128.MinValue, MaxMagnitude(Int256.MinValue, Int256.MaxValue) == Int256.MinValue);
    }

    [Fact(DisplayName = "Generic Conversions From Other Types Check, Saturate Or Truncate.")]
    public void GenericConversionsFrom()
    {
        Assert.Equal((Int256)(-5), ConvertChecked<Int256>.From(-5));

        Assert.Equal((Int256)200, ConvertChecked<Int256>.From((byte)200));

        Assert.Equal(Int256.MaxValue, ConvertChecked<Int256>.From(Max));

        Assert.Throws<OverflowException>(() => ConvertChecked<Int256>.From(Max + 1));

        Assert.Throws<OverflowException>(() => ConvertChecked<Int256>.From(Min - 1));

        Assert.Equal(Int256.MaxValue, ConvertSaturating<Int256>.From(Max + 10));

        Assert.Equal(Int256.MinValue, ConvertSaturating<Int256>.From(Min - 10));

        Assert.Equal((Int256)(-7), ConvertSaturating<Int256>.From(-7L));

        Assert.Equal((Int256)5, ConvertTruncating<Int256>.From(Modulus + 5));

        Assert.Equal(Int256.MinValue, ConvertTruncating<Int256>.From(Max + 1));

        Assert.Equal(Int256.NegativeOne, ConvertTruncating<Int256>.From(Modulus - 1));

        Assert.Equal((Int256)(-9), ConvertTruncating<Int256>.From((Int128)(-9)));

        Assert.Equal(Make(ulong.MaxValue), ConvertChecked<Int256>.From(ulong.MaxValue));

        Assert.Throws<NotSupportedException>(() => ConvertChecked<Int256>.From(1.5));
    }

    [Fact(DisplayName = "Generic Conversions To Other Types Check, Saturate Or Truncate.")]
    public void GenericConversionsTo()
    {
        Assert.Equal(-5L, ConvertChecked<long>.From((Int256)(-5)));

        Assert.Throws<OverflowException>(() => ConvertChecked<long>.From(Int256.MaxValue));

        Assert.Throws<OverflowException>(() => ConvertChecked<ulong>.From(Int256.NegativeOne));

        Assert.Equal(int.MaxValue, ConvertSaturating<int>.From(Int256.MaxValue));

        Assert.Equal(int.MinValue, ConvertSaturating<int>.From(Int256.MinValue));

        Assert.Equal(0UL, ConvertSaturating<ulong>.From(Int256.NegativeOne));

        Assert.Equal(ulong.MaxValue, ConvertTruncating<ulong>.From(Int256.NegativeOne));

        Assert.Equal(Min, ConvertChecked<BigInteger>.From(Int256.MinValue));

        Assert.Equal(Int128.MinValue, ConvertChecked<Int128>.From((Int256)Int128.MinValue));
    }

    [Fact(DisplayName = "Generic Conversions Between The Signed And Unsigned Word Go By Value.")]
    public void GenericConversionsBetweenWords()
    {
        Assert.Equal((Int256)5, ConvertChecked<Int256>.From(new UInt256(5)));

        Assert.Throws<OverflowException>(() => ConvertChecked<Int256>.From(UInt256.MaxValue));

        Assert.Equal(Int256.MaxValue, ConvertSaturating<Int256>.From(UInt256.MaxValue));

        Assert.Equal(Int256.NegativeOne, ConvertTruncating<Int256>.From(UInt256.MaxValue));

        Assert.Equal(new UInt256(5), ConvertChecked<UInt256>.From((Int256)5));

        Assert.Throws<OverflowException>(() => ConvertChecked<UInt256>.From(Int256.NegativeOne));

        Assert.Equal(UInt256.Zero, ConvertSaturating<UInt256>.From(Int256.NegativeOne));

        Assert.Equal(UInt256.MaxValue, ConvertTruncating<UInt256>.From(Int256.NegativeOne));
    }

    [Fact(DisplayName = "The Type Works As A Generic Signed Number In A Sum.")]
    public void GenericSum()
    {
        // Arrange
        Int256[] Values = [5, -7, Int256.MaxValue, Int256.MinValue, 2];

        // Act
        var Total = Sum(Values);

        // Assert
        Assert.Equal((Int256)(-1), Total);
    }

    private static TNumber Zero<TNumber>() where TNumber : INumberBase<TNumber> => TNumber.Zero;

    private static TNumber One<TNumber>() where TNumber : INumberBase<TNumber> => TNumber.One;

    private static TNumber NegativeOne<TNumber>() where TNumber : ISignedNumber<TNumber> => TNumber.NegativeOne;

    private static TNumber MinValue<TNumber>() where TNumber : IMinMaxValue<TNumber> => TNumber.MinValue;

    private static TNumber MaxValue<TNumber>() where TNumber : IMinMaxValue<TNumber> => TNumber.MaxValue;

    private static TNumber AdditiveIdentity<TNumber>() where TNumber : IAdditiveIdentity<TNumber, TNumber> => TNumber.AdditiveIdentity;

    private static TNumber MultiplicativeIdentity<TNumber>() where TNumber : IMultiplicativeIdentity<TNumber, TNumber> => TNumber.MultiplicativeIdentity;

    private static TNumber AllBitsSet<TNumber>() where TNumber : IBinaryNumber<TNumber> => TNumber.AllBitsSet;

    private static int Radix<TNumber>() where TNumber : INumberBase<TNumber> => TNumber.Radix;

    private static bool IsNegative<TNumber>(TNumber Value) where TNumber : INumberBase<TNumber> => TNumber.IsNegative(Value);

    private static bool IsPositive<TNumber>(TNumber Value) where TNumber : INumberBase<TNumber> => TNumber.IsPositive(Value);

    private static int BitLength<TNumber>(TNumber Value) where TNumber : IBinaryInteger<TNumber> => Value.GetShortestBitLength();

    private static TNumber MaxMagnitude<TNumber>(TNumber Left, TNumber Right) where TNumber : INumberBase<TNumber> => TNumber.MaxMagnitude(Left, Right);

    private static TNumber MinMagnitude<TNumber>(TNumber Left, TNumber Right) where TNumber : INumberBase<TNumber> => TNumber.MinMagnitude(Left, Right);

    private static int SignOf<TNumber>(TNumber Value) where TNumber : INumber<TNumber> => TNumber.Sign(Value);

    private static class ConvertChecked<TNumber>
        where TNumber : INumberBase<TNumber>
    {
        public static TNumber From<TOther>(TOther Value) where TOther : INumberBase<TOther> => TNumber.CreateChecked(Value);
    }

    private static class ConvertSaturating<TNumber>
        where TNumber : INumberBase<TNumber>
    {
        public static TNumber From<TOther>(TOther Value) where TOther : INumberBase<TOther> => TNumber.CreateSaturating(Value);
    }

    private static class ConvertTruncating<TNumber>
        where TNumber : INumberBase<TNumber>
    {
        public static TNumber From<TOther>(TOther Value) where TOther : INumberBase<TOther> => TNumber.CreateTruncating(Value);
    }

    private static TNumber Sum<TNumber>(ReadOnlySpan<TNumber> Values)
        where TNumber : INumberBase<TNumber>
    {
        var Total = TNumber.Zero;

        foreach (var Value in Values)
            Total = unchecked(Total + Value);

        return Total;
    }
}
