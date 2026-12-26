namespace Texnomic.Types.Extensions.Tests;

public sealed partial class UInt256Tests
{
    [Theory(DisplayName = "SignedDivide Truncates Toward Zero In Two's Complement.")]
    [MemberData(nameof(EdgePairs))]
    public void SignedDivideTruncates(string Left, string Right)
    {
        // Arrange
        var Divisor = Signed(Number(Right));

        var Expected = Divisor.IsZero
            ? BigInteger.Zero
            : Wrap(BigInteger.Divide(Signed(Number(Left)), Divisor));

        // Act
        var Quotient = UInt256.SignedDivide(Word(Left), Word(Right));

        // Assert
        Assert.Equal(Expected, Quotient.ToBigInteger());
    }

    [Theory(DisplayName = "SignedMod Takes The Sign Of The Dividend.")]
    [MemberData(nameof(EdgePairs))]
    public void SignedModDividendSign(string Left, string Right)
    {
        // Arrange
        var Divisor = Signed(Number(Right));

        var Expected = Divisor.IsZero
            ? BigInteger.Zero
            : Wrap(BigInteger.Remainder(Signed(Number(Left)), Divisor));

        // Act
        var Remainder = UInt256.SignedMod(Word(Left), Word(Right));

        // Assert
        Assert.Equal(Expected, Remainder.ToBigInteger());
    }

    [Fact(DisplayName = "SignedDivide Of The Smallest Value By Minus One Is The Smallest Value.")]
    public void SignedDivideMinimumByMinusOne()
    {
        // Arrange: -2^255 / -1 = 2^255 does not fit in 255 bits; the EVM defines it as -2^255.
        var Minimum = Word(SignBit);

        var MinusOne = UInt256.MaxValue;

        // Act
        var Quotient = UInt256.SignedDivide(Minimum, MinusOne);

        // Assert
        Assert.Equal(Minimum, Quotient);
    }

    [Fact(DisplayName = "SignedMod Of The Smallest Value By Minus One Is Zero.")]
    public void SignedModMinimumByMinusOne()
    {
        // Arrange
        var Minimum = Word(SignBit);

        // Act
        var Remainder = UInt256.SignedMod(Minimum, UInt256.MaxValue);

        // Assert
        Assert.Equal(UInt256.Zero, Remainder);
    }

    [Theory(DisplayName = "SignedDivide And SignedMod Match Hand-Computed Results.")]
    [InlineData(7, 2, 3, 1)]
    [InlineData(-7, 2, -3, -1)]
    [InlineData(7, -2, -3, 1)]
    [InlineData(-7, -2, 3, -1)]
    [InlineData(-8, 2, -4, 0)]
    [InlineData(1, -1, -1, 0)]
    public void SignedSmallNumbers(long Left, long Right, long Quotient, long Remainder)
    {
        // Arrange
        var Dividend = Word(Wrap(Left));

        var Divisor = Word(Wrap(Right));

        // Act
        var ActualQuotient = UInt256.SignedDivide(Dividend, Divisor);

        var ActualRemainder = UInt256.SignedMod(Dividend, Divisor);

        // Assert
        Assert.Equal(Word(Wrap(Quotient)), ActualQuotient);

        Assert.Equal(Word(Wrap(Remainder)), ActualRemainder);
    }

    [Theory(DisplayName = "Signed Operations Return Zero For A Zero Divisor.")]
    [MemberData(nameof(Edges))]
    public void SignedZeroDivisor(string Value)
    {
        // Act
        var Quotient = UInt256.SignedDivide(Word(Value), UInt256.Zero);

        var Remainder = UInt256.SignedMod(Word(Value), UInt256.Zero);

        // Assert
        Assert.Equal(UInt256.Zero, Quotient);

        Assert.Equal(UInt256.Zero, Remainder);
    }

    [Theory(DisplayName = "SignExtend Extends From Every Byte Boundary.")]
    [MemberData(nameof(EdgeByteIndexes))]
    public void SignExtendBoundaries(string Value, int ByteIndex)
    {
        // Arrange
        var Expected = ExtendSign(Number(Value), ByteIndex);

        // Act
        var Extended = UInt256.SignExtend(ByteIndex, Word(Value));

        // Assert
        Assert.Equal(Expected, Extended.ToBigInteger());
    }

    [Theory(DisplayName = "SignExtend Matches Hand-Computed Words.")]
    [InlineData(0, "7f", "7f")]
    [InlineData(0, "80", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff80")]
    [InlineData(0, "1ff", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    [InlineData(0, "17f", "7f")]
    [InlineData(1, "8000", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff8000")]
    [InlineData(1, "7fff", "7fff")]
    [InlineData(7, "8000000000000000", "ffffffffffffffffffffffffffffffffffffffffffffffff8000000000000000")]
    [InlineData(8, "8000000000000000", "8000000000000000")]
    [InlineData(30, "80000000000000000000000000000000000000000000000000000000000000", "ff80000000000000000000000000000000000000000000000000000000000000")]
    [InlineData(31, "8000000000000000000000000000000000000000000000000000000000000000", "8000000000000000000000000000000000000000000000000000000000000000")]
    public void SignExtendKnownAnswers(int ByteIndex, string Value, string Expected)
    {
        // Act
        var Extended = UInt256.SignExtend(ByteIndex, Word(Value));

        // Assert
        Assert.Equal(Word(Expected), Extended);
    }

    [Fact(DisplayName = "SignExtend Has One Signature: An Int Index, Then The Word.")]
    public void SignExtendSingleSignature()
    {
        // Arrange: with an int index and a word value a swapped call does not compile
        // (UInt256.SignExtend(Value, 0) is error CS1503), so the shape is pinned.
        var Methods = typeof(UInt256).GetMethods().Where(Method => Method.Name is nameof(UInt256.SignExtend)).ToArray();

        // Act
        var Parameters = Methods.Single().GetParameters();

        // Assert
        Assert.Equal(["ByteIndex", "Value"], Parameters.Select(Parameter => Parameter.Name));

        Assert.Equal([typeof(int), typeof(UInt256)], Parameters.Select(Parameter => Parameter.ParameterType));
    }

    [Fact(DisplayName = "SignExtend Reads Its First Argument As The Index, Not The Value.")]
    public void SignExtendArgumentOrder()
    {
        // Arrange: byte 0 of 0x80 has its sign bit set, so extending 0x80 from index 0 fills
        // with ones.
        var Value = new UInt256(0x80);

        // Act
        var Extended = UInt256.SignExtend(0, Value);

        // Assert
        Assert.Equal(Negative(0x80), Extended);
    }

    [Theory(DisplayName = "A Stack Word Passed Through ToInt32Saturating Leaves The Value Unchanged From Index 31 Up.")]
    [InlineData("1e", false)]
    [InlineData("1f", true)]
    [InlineData("20", true)]
    [InlineData("7fffffff", true)]
    [InlineData("80000000", true)]
    [InlineData("10000000000000001", true)]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", true)]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", true)]
    public void SignExtendStackWordIndex(string Index, bool Unchanged)
    {
        // Arrange: a value whose bit 247 is set, the sign bit of byte 30, with nothing above.
        var Value = Word($"80{new string('0', 60)}");

        var Popped = Word(Index);

        // Act
        var Extended = UInt256.SignExtend(Popped.ToInt32Saturating(), Value);

        // Assert: index 30 extends the sign into the top byte; 31 and above change nothing.
        Assert.Equal(Unchanged, Extended == Value);

        Assert.Equal(ExtendSign(Value.ToBigInteger(), Unchanged ? 31 : 30), Extended.ToBigInteger());
    }

    [Theory(DisplayName = "SignExtend Rejects A Negative Index.")]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void SignExtendNegativeIndex(int ByteIndex)
    {
        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => UInt256.SignExtend(ByteIndex, UInt256.One));
    }

    [Theory(DisplayName = "SignedLessThan And SignedGreaterThan Compare As Two's Complement.")]
    [MemberData(nameof(EdgePairs))]
    public void SignedComparison(string Left, string Right)
    {
        // Arrange
        var ExpectedLess = Signed(Number(Left)) < Signed(Number(Right));

        var ExpectedGreater = Signed(Number(Left)) > Signed(Number(Right));

        // Act
        var Less = UInt256.SignedLessThan(Word(Left), Word(Right));

        var Greater = UInt256.SignedGreaterThan(Word(Left), Word(Right));

        // Assert
        Assert.Equal(ExpectedLess, Less);

        Assert.Equal(ExpectedGreater, Greater);
    }

    [Fact(DisplayName = "Minus One Is Signed Less Than Zero But Unsigned Greater.")]
    public void SignedVersusUnsigned()
    {
        // Arrange
        var MinusOne = Negative(1);

        // Assert
        Assert.True(UInt256.SignedLessThan(MinusOne, UInt256.Zero));

        Assert.True(MinusOne > UInt256.Zero);
    }

    /// <summary>EVM SIGNEXTEND written directly from the Yellow Paper definition.</summary>
    private static BigInteger ExtendSign(BigInteger Value, int ByteIndex)
    {
        if (ByteIndex >= 31)
            return Value;

        var Bits = 8 * (ByteIndex + 1);

        var Low = Value & ((BigInteger.One << Bits) - 1);

        return Low >= BigInteger.One << (Bits - 1)
            ? Wrap(Low - (BigInteger.One << Bits))
            : Low;
    }
}
