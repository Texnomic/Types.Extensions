namespace Texnomic.Types.Extensions.Tests;

public sealed partial class Int256Tests
{
    [Fact(DisplayName = "And, Or, Xor And Complement Match BigInteger On Every Pair Of Edge Values.")]
    public void EdgeBitwise()
    {
        foreach (var Left in Edges)
        {
            foreach (var Right in Edges)
                AssertBitwise(Left, Right);
        }
    }

    [Fact(DisplayName = "And, Or, Xor And Complement Match BigInteger On Random Operands.")]
    public void RandomBitwise()
    {
        // Arrange
        var Random = new Random(2101);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
            AssertBitwise(NextOperand(Random), NextOperand(Random));
    }

    [Fact(DisplayName = "Shift Operators Mask The Count And The EVM Path Through UInt256 Saturates, On Every Edge Value And Count.")]
    public void EdgeShifts()
    {
        foreach (var Number in Edges)
        {
            foreach (var Count in ShiftCounts)
                AssertShift(Number, Count);
        }
    }

    [Fact(DisplayName = "Shift Operators Mask The Count And The EVM Path Through UInt256 Saturates, On Random Operands And Counts.")]
    public void RandomShifts()
    {
        // Arrange
        var Random = new Random(2201);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
            AssertShift(NextOperand(Random), Random.Next(0, 300));
    }

    [Theory(DisplayName = "A Negative Operator Shift Count Is Masked To Its Low Eight Bits.")]
    [InlineData(-1, 255)]
    [InlineData(-255, 1)]
    [InlineData(-256, 0)]
    [InlineData(int.MinValue, 0)]
    public void NegativeOperatorShiftCount(int Count, int Effective)
    {
        // Arrange
        var Value = Make(-(BigInteger.One << 200) + 12345);

        // Assert
        Assert.Equal(Value << Effective, Value << Count);

        Assert.Equal(Value >> Effective, Value >> Count);

        Assert.Equal(Value >>> Effective, Value >>> Count);
    }

    [Fact(DisplayName = "Right Shift Is Arithmetic On A Negative Value And The Unsigned Right Shift Is Logical.")]
    public void RightShiftKinds()
    {
        // Arrange
        Int256 MinusEight = -8;

        // Assert
        Assert.Equal((Int256)(-4), MinusEight >> 1);

        Assert.Equal(Int256.NegativeOne, MinusEight >> 255);

        Assert.Equal(Int256.NegativeOne, Int256.MinValue >> 255);

        Assert.Equal(Int256.One, Int256.MinValue >>> 255);

        Assert.Equal(Int256.MaxValue, Int256.NegativeOne >>> 1);

    }

    [Theory(DisplayName = "EVM SAR And SHL Are Reached Through The Unsigned Reading And Saturate At A Count Of 256.")]
    [InlineData(256)]
    [InlineData(257)]
    [InlineData(1000)]
    [InlineData(int.MaxValue)]
    public void EvmShiftsThroughUnsigned(int Count)
    {
        // Arrange
        Int256 MinusEight = -8;

        // Act: the documented path. The count is typed int and the value UInt256, so they cannot be swapped.
        var Sar = UInt256.ShiftRightArithmetic(Count, MinusEight.AsUnsigned()).AsSigned();

        var SarOfPositive = UInt256.ShiftRightArithmetic(Count, Int256.MaxValue.AsUnsigned()).AsSigned();

        var Shl = UInt256.ShiftLeft(Count, Int256.NegativeOne.AsUnsigned()).AsSigned();

        // Assert
        Assert.Equal(Int256.NegativeOne, Sar);

        Assert.Equal(Int256.Zero, SarOfPositive);

        Assert.Equal(Int256.Zero, Shl);

        Assert.Equal((Int256)(-4), UInt256.ShiftRightArithmetic(1, MinusEight.AsUnsigned()).AsSigned());

        Assert.Equal(Int256.MinValue, UInt256.ShiftLeft(255, Int256.One.AsUnsigned()).AsSigned());
    }

    [Fact(DisplayName = "Comparison Is Signed On Every Pair Of Edge Values.")]
    public void EdgeComparison()
    {
        foreach (var Left in Edges)
        {
            foreach (var Right in Edges)
                AssertComparison(Left, Right);
        }
    }

    [Fact(DisplayName = "Comparison Is Signed On Random Operands.")]
    public void RandomComparison()
    {
        // Arrange
        var Random = new Random(2301);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var Left = NextOperand(Random);

            AssertComparison(Left, NextOperand(Random));

            AssertComparison(Left, Left);
        }
    }

    [Fact(DisplayName = "CompareTo And Equals On A Boxed Value Follow The Framework Contract.")]
    public void BoxedComparison()
    {
        // Arrange
        Int256 Five = 5;

        object Boxed = (Int256)5;

        // Assert
        Assert.Equal(0, Five.CompareTo(Boxed));

        Assert.Equal(1, Five.CompareTo(null));

        Assert.Throws<ArgumentException>(() => Five.CompareTo((object)5L));

        Assert.True(Five.Equals(Boxed));

        Assert.False(Five.Equals((object)5L));

        Assert.False(Five.Equals((object)new UInt256(5)));

        Assert.False(Five.Equals(null));
    }

    private static void AssertBitwise(BigInteger Left, BigInteger Right)
    {
        // Arrange: BigInteger's bitwise operators read a negative operand as infinite two's complement.
        var First = Make(Left);

        var Second = Make(Right);

        // Assert
        AssertEqual(Left & Right, First & Second, $"{Left} & {Right}");

        AssertEqual(Left | Right, First | Second, $"{Left} | {Right}");

        AssertEqual(Left ^ Right, First ^ Second, $"{Left} ^ {Right}");

        AssertEqual(-Left - 1, ~First, $"~{Left}");
    }

    private static void AssertShift(BigInteger Number, int Count)
    {
        // Arrange
        var Value = Make(Number);

        var Masked = Count & 255;

        var Unsigned = Number.Sign < 0
            ? Number + Modulus
            : Number;

        // Assert: operators use the masked count; BigInteger's right shift is arithmetic.
        AssertEqual(Reduce(Number << Masked), Value << Count, $"{Number} << {Count}");

        AssertEqual(Number >> Masked, Value >> Count, $"{Number} >> {Count}");

        AssertEqual(Reduce(Unsigned >> Masked), Value >>> Count, $"{Number} >>> {Count}");

        // Assert: the EVM shifts, reached through the unsigned reading, saturate at 256.
        var Left = Count >= 256
            ? BigInteger.Zero
            : Reduce(Number << Count);

        var Right = Count >= 256
            ? (Number.Sign < 0 ? BigInteger.MinusOne : BigInteger.Zero)
            : Number >> Count;

        AssertEqual(Left, UInt256.ShiftLeft(Count, Value.AsUnsigned()).AsSigned(), $"ShiftLeft({Count}, {Number})");

        AssertEqual(Right, UInt256.ShiftRightArithmetic(Count, Value.AsUnsigned()).AsSigned(), $"ShiftRightArithmetic({Count}, {Number})");
    }

    private static void AssertComparison(BigInteger Left, BigInteger Right)
    {
        // Arrange
        var First = Make(Left);

        var Second = Make(Right);

        var Expected = Left.CompareTo(Right);

        // Act
        var Matches = Math.Sign(First.CompareTo(Second)) == Math.Sign(Expected)
                      && (First < Second) == (Expected < 0)
                      && (First > Second) == (Expected > 0)
                      && (First <= Second) == (Expected <= 0)
                      && (First >= Second) == (Expected >= 0)
                      && (First == Second) == (Expected is 0)
                      && (First != Second) == (Expected is not 0)
                      && First.Equals(Second) == (Expected is 0)
                      && (Expected is not 0 || First.GetHashCode() == Second.GetHashCode())
                      && Read(Int256.Max(First, Second)) == BigInteger.Max(Left, Right)
                      && Read(Int256.Min(First, Second)) == BigInteger.Min(Left, Right);

        // Assert
        if (Matches is false)
            Assert.Fail($"Comparison of {Left} and {Right} disagrees with BigInteger.");
    }
}
