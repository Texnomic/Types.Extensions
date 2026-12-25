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
        var Extended = UInt256.SignExtend(new UInt256((ulong)ByteIndex), Word(Value));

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
    public void SignExtendKnownAnswers(ulong ByteIndex, string Value, string Expected)
    {
        // Act
        var Extended = UInt256.SignExtend(new UInt256(ByteIndex), Word(Value));

        // Assert
        Assert.Equal(Word(Expected), Extended);
    }

    [Fact(DisplayName = "SignExtend Has One Signature: Two Words, Index First.")]
    public void SignExtendSingleSignature()
    {
        // Arrange: the public surface is pinned so that a change to it is a deliberate one.
        var Methods = typeof(UInt256).GetMethods().Where(Method => Method.Name is nameof(UInt256.SignExtend)).ToArray();

        // Act
        var Parameters = Methods.Single().GetParameters();

        // Assert
        Assert.Equal(["ByteIndex", "Value"], Parameters.Select(Parameter => Parameter.Name));

        Assert.All(Parameters, Parameter => Assert.Equal(typeof(UInt256), Parameter.ParameterType));
    }

    [Fact(DisplayName = "Known Hazard: A Swapped SignExtend Call With A Literal Index Compiles And Gives A Wrong Word.")]
    public void SignExtendSwappedLiteralHazard()
    {
        // Arrange: this pins a known hazard, not a feature. Both parameters are UInt256 and
        // integer values convert to UInt256 implicitly, so (Value, 0) compiles and is read as
        // (ByteIndex: Value, Value: 0). Removing the int-index overload did not remove this.
        var Value = new UInt256(0x80);

        byte Index = 0;

        // Act
        var Intended = UInt256.SignExtend(0, Value);

        var SwappedLiteral = UInt256.SignExtend(Value, 0);

        var SwappedByte = UInt256.SignExtend(Value, Index);

        // Assert: 0x80 extended from byte 0 is all ones above bit 7; 0 extended from byte 128 is 0.
        Assert.Equal(Negative(0x80), Intended);

        Assert.Equal(UInt256.Zero, SwappedLiteral);

        Assert.Equal(UInt256.Zero, SwappedByte);
    }

    [Fact(DisplayName = "SignExtend Reads Its First Argument As The Index, Not The Value.")]
    public void SignExtendArgumentOrder()
    {
        // Arrange: byte 0 of 0x80 has its sign bit set, so extending 0x80 from index 0 fills
        // with ones, while extending 0 from index 0x80 leaves 0.
        var Value = new UInt256(0x80);

        // Act
        var Extended = UInt256.SignExtend(UInt256.Zero, Value);

        var FromLiteral = UInt256.SignExtend(0, Value);

        // Assert
        Assert.Equal(Negative(0x80), Extended);

        Assert.Equal(Extended, FromLiteral);
    }

    [Fact(DisplayName = "SignExtend Leaves The Value Unchanged For An Index Beyond 64 Bits.")]
    public void SignExtendHugeIndex()
    {
        // Arrange
        var Value = new UInt256(0x80);

        var Index = Word(SignBit);

        // Act
        var Extended = UInt256.SignExtend(Index, Value);

        // Assert
        Assert.Equal(Value, Extended);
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
