namespace Texnomic.Types.Extensions.Tests;

public sealed partial class UInt256Tests
{
    [Theory(DisplayName = "And, Or And Xor Work Bit By Bit.")]
    [MemberData(nameof(EdgePairs))]
    public void BitwiseBinary(string Left, string Right)
    {
        // Act
        var And = UInt256.And(Word(Left), Word(Right));

        var Or = UInt256.Or(Word(Left), Word(Right));

        var Xor = UInt256.Xor(Word(Left), Word(Right));

        // Assert
        Assert.Equal(Number(Left) & Number(Right), And.ToBigInteger());

        Assert.Equal(Number(Left) | Number(Right), Or.ToBigInteger());

        Assert.Equal(Number(Left) ^ Number(Right), Xor.ToBigInteger());

        Assert.Equal(And, Word(Left) & Word(Right));

        Assert.Equal(Or, Word(Left) | Word(Right));

        Assert.Equal(Xor, Word(Left) ^ Word(Right));
    }

    [Theory(DisplayName = "Not Flips Every One Of The 256 Bits.")]
    [MemberData(nameof(Edges))]
    public void NotFlips(string Value)
    {
        // Arrange
        var Expected = Modulus - 1 - Number(Value);

        // Act
        var Named = UInt256.Not(Word(Value));

        var Operator = ~Word(Value);

        // Assert
        Assert.Equal(Expected, Named.ToBigInteger());

        Assert.Equal(Expected, Operator.ToBigInteger());
    }

    [Theory(DisplayName = "ShiftLeft Drops Bits Past 2^256 And Gives Zero From 256 Up.")]
    [MemberData(nameof(EdgeShifts))]
    public void ShiftLeftEvm(string Value, int Shift)
    {
        // Arrange
        var Expected = Wrap(Number(Value) << Shift);

        // Act
        var FromInt = UInt256.ShiftLeft(Shift, Word(Value));

        var FromWord = UInt256.ShiftLeft(new UInt256((ulong)Shift), Word(Value));

        // Assert
        Assert.Equal(Expected, FromInt.ToBigInteger());

        Assert.Equal(Expected, FromWord.ToBigInteger());
    }

    [Theory(DisplayName = "ShiftRight Fills With Zeros And Gives Zero From 256 Up.")]
    [MemberData(nameof(EdgeShifts))]
    public void ShiftRightEvm(string Value, int Shift)
    {
        // Arrange
        var Expected = Number(Value) >> Shift;

        // Act
        var FromInt = UInt256.ShiftRight(Shift, Word(Value));

        var FromWord = UInt256.ShiftRight(new UInt256((ulong)Shift), Word(Value));

        // Assert
        Assert.Equal(Expected, FromInt.ToBigInteger());

        Assert.Equal(Expected, FromWord.ToBigInteger());
    }

    [Theory(DisplayName = "ShiftRightArithmetic Fills With The Sign Bit.")]
    [MemberData(nameof(EdgeShifts))]
    public void ShiftRightArithmeticEvm(string Value, int Shift)
    {
        // Arrange: BigInteger shifts a negative number arithmetically, rounding toward
        // negative infinity, which is the EVM SAR rule.
        var Expected = Wrap(Signed(Number(Value)) >> Shift);

        // Act
        var FromInt = UInt256.ShiftRightArithmetic(Shift, Word(Value));

        var FromWord = UInt256.ShiftRightArithmetic(new UInt256((ulong)Shift), Word(Value));

        // Assert
        Assert.Equal(Expected, FromInt.ToBigInteger());

        Assert.Equal(Expected, FromWord.ToBigInteger());
    }

    [Fact(DisplayName = "Named Shifts Take The Shift Count First, In EVM Stack Order.")]
    public void ShiftArgumentOrder()
    {
        // Arrange: 1 shifted left by 4 is 16, while 4 shifted left by 1 is 8, so a swapped
        // pair of words gives a different answer.
        var Four = new UInt256(4);

        var Sixteen = new UInt256(16);

        var MinusSixteen = Negative(16);

        // Assert
        Assert.Equal(Sixteen, UInt256.ShiftLeft(Four, UInt256.One));

        Assert.Equal(UInt256.One, UInt256.ShiftRight(Four, Sixteen));

        Assert.Equal(Negative(1), UInt256.ShiftRightArithmetic(Four, MinusSixteen));

        Assert.Equal(Sixteen, UInt256.ShiftLeft(4, UInt256.One));

        Assert.Equal(UInt256.One, UInt256.ShiftRight(4, Sixteen));

        Assert.Equal(Negative(1), UInt256.ShiftRightArithmetic(4, MinusSixteen));
    }

    [Fact(DisplayName = "A Swapped Call With A Literal Count Compiles And Binds To The All-Word Overload.")]
    public void ShiftSwappedLiteralBinds()
    {
        // Arrange: this pins a hazard, not a feature. With the arguments swapped, (Value, 8)
        // cannot bind to (int Shift, UInt256 Value), but the literal converts to UInt256, so
        // the call binds to (UInt256 Shift, UInt256 Value) and shifts 8 by Value.
        var Value = new UInt256(1);

        byte Count = 8;

        // Act
        var Intended = UInt256.ShiftLeft(8, Value);

        var SwappedLiteral = UInt256.ShiftLeft(Value, 8);

        var SwappedByte = UInt256.ShiftLeft(Value, Count);

        var SwappedUInt64 = UInt256.ShiftLeft(Value, 8UL);

        // Assert: 1 shifted left by 8 is 256; 8 shifted left by 1 is 16.
        Assert.Equal(new UInt256(256), Intended);

        Assert.Equal(new UInt256(16), SwappedLiteral);

        Assert.Equal(new UInt256(16), SwappedByte);

        Assert.Equal(new UInt256(16), SwappedUInt64);
    }

    [Fact(DisplayName = "Shifts By 256 Or More Saturate As The EVM Requires.")]
    public void ShiftSaturation()
    {
        // Arrange
        var MinusOne = UInt256.MaxValue;

        var Positive = Word($"7{new string('f', 63)}");

        var Huge = Word(SignBit);

        // Assert
        Assert.Equal(UInt256.Zero, UInt256.ShiftLeft(256, MinusOne));

        Assert.Equal(UInt256.Zero, UInt256.ShiftRight(256, MinusOne));

        Assert.Equal(UInt256.MaxValue, UInt256.ShiftRightArithmetic(256, MinusOne));

        Assert.Equal(UInt256.Zero, UInt256.ShiftRightArithmetic(256, Positive));

        Assert.Equal(UInt256.Zero, UInt256.ShiftLeft(Huge, MinusOne));

        Assert.Equal(UInt256.Zero, UInt256.ShiftRight(Huge, MinusOne));

        Assert.Equal(UInt256.MaxValue, UInt256.ShiftRightArithmetic(Huge, MinusOne));

        Assert.Equal(UInt256.Zero, UInt256.ShiftRightArithmetic(Huge, Positive));
    }

    [Fact(DisplayName = "ShiftRightArithmetic By 255 Leaves Only The Sign.")]
    public void ShiftRightArithmeticSignOnly()
    {
        // Arrange
        var Smallest = Word(SignBit);

        var Largest = Word(SignBit - 1);

        // Act
        var Negative = UInt256.ShiftRightArithmetic(255, Smallest);

        var Positive = UInt256.ShiftRightArithmetic(255, Largest);

        // Assert
        Assert.Equal(UInt256.MaxValue, Negative);

        Assert.Equal(UInt256.Zero, Positive);
    }

    [Theory(DisplayName = "Named Shifts Reject A Negative Count.")]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void ShiftNegativeCount(int Shift)
    {
        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => UInt256.ShiftLeft(Shift, UInt256.One));

        Assert.Throws<ArgumentOutOfRangeException>(() => UInt256.ShiftRight(Shift, UInt256.One));

        Assert.Throws<ArgumentOutOfRangeException>(() => UInt256.ShiftRightArithmetic(Shift, UInt256.One));
    }

    [Theory(DisplayName = "Shift Operators Mask The Count To Eight Bits Like Other .NET Integers.")]
    [MemberData(nameof(EdgeShifts))]
    public void ShiftOperatorsMask(string Value, int Shift)
    {
        // Arrange
        var Masked = Shift & 255;

        // Act
        var Left = Word(Value) << Shift;

        var Right = Word(Value) >> Shift;

        var Unsigned = Word(Value) >>> Shift;

        // Assert
        Assert.Equal(Wrap(Number(Value) << Masked), Left.ToBigInteger());

        Assert.Equal(Number(Value) >> Masked, Right.ToBigInteger());

        Assert.Equal(Right, Unsigned);
    }

    [Fact(DisplayName = "The Shift Operator By 256 Is A Shift By Zero, Unlike ShiftLeft.")]
    public void ShiftOperatorVersusEvm()
    {
        // Act
        var Operator = UInt256.One << 256;

        var Evm = UInt256.ShiftLeft(256, UInt256.One);

        // Assert
        Assert.Equal(UInt256.One, Operator);

        Assert.Equal(UInt256.Zero, Evm);
    }

    [Theory(DisplayName = "GetByte Counts From The Most Significant Byte And Gives Zero Past 31.")]
    [MemberData(nameof(EdgeByteIndexes))]
    public void GetByteEvm(string Value, int Index)
    {
        // Arrange
        var Expected = Index >= 32
            ? (byte)0
            : (byte)((Number(Value) >> (8 * (31 - Index))) & 0xff);

        // Act
        var FromInt = Word(Value).GetByte(Index);

        var FromWord = Word(Value).GetByte(new UInt256((ulong)Index));

        // Assert
        Assert.Equal(Expected, FromInt);

        Assert.Equal(Expected, FromWord);
    }

    [Fact(DisplayName = "GetByte Reads Each Byte Of A Word In Order.")]
    public void GetByteSequence()
    {
        // Arrange
        var Bytes = Enumerable.Range(1, 32).Select(Index => (byte)Index).ToArray();

        var Value = new UInt256(Bytes);

        // Act
        var Read = Enumerable.Range(0, 32).Select(Index => Value.GetByte(Index)).ToArray();

        // Assert
        Assert.Equal(Bytes, Read);
    }

    [Fact(DisplayName = "GetByte Rejects A Negative Index And Gives Zero For A Huge One.")]
    public void GetByteOutOfRange()
    {
        // Arrange
        var Value = UInt256.MaxValue;

        // Assert
        Assert.Throws<ArgumentOutOfRangeException>(() => Value.GetByte(-1));

        Assert.Equal(0, Value.GetByte(Word(SignBit)));
    }
}
