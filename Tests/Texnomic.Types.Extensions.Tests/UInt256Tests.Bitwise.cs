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
        var Shifted = UInt256.ShiftLeft(Shift, Word(Value));

        // Assert
        Assert.Equal(Expected, Shifted.ToBigInteger());
    }

    [Theory(DisplayName = "ShiftRight Fills With Zeros And Gives Zero From 256 Up.")]
    [MemberData(nameof(EdgeShifts))]
    public void ShiftRightEvm(string Value, int Shift)
    {
        // Arrange
        var Expected = Number(Value) >> Shift;

        // Act
        var Shifted = UInt256.ShiftRight(Shift, Word(Value));

        // Assert
        Assert.Equal(Expected, Shifted.ToBigInteger());
    }

    [Theory(DisplayName = "ShiftRightArithmetic Fills With The Sign Bit.")]
    [MemberData(nameof(EdgeShifts))]
    public void ShiftRightArithmeticEvm(string Value, int Shift)
    {
        // Arrange: BigInteger shifts a negative number arithmetically, rounding toward
        // negative infinity, which is the EVM SAR rule.
        var Expected = Wrap(Signed(Number(Value)) >> Shift);

        // Act
        var Shifted = UInt256.ShiftRightArithmetic(Shift, Word(Value));

        // Assert
        Assert.Equal(Expected, Shifted.ToBigInteger());
    }

    [Fact(DisplayName = "Named Shifts Take The Shift Count First, In EVM Stack Order.")]
    public void ShiftArgumentOrder()
    {
        // Arrange: 1 shifted left by 4 is 16, while 4 shifted left by 1 would be 8.
        var Sixteen = new UInt256(16);

        var MinusSixteen = Negative(16);

        // Assert
        Assert.Equal(Sixteen, UInt256.ShiftLeft(4, UInt256.One));

        Assert.Equal(UInt256.One, UInt256.ShiftRight(4, Sixteen));

        Assert.Equal(Negative(1), UInt256.ShiftRightArithmetic(4, MinusSixteen));
    }

    [Theory(DisplayName = "Each Named Shift Has One Signature: An Int Count, Then The Word.")]
    [InlineData(nameof(UInt256.ShiftLeft))]
    [InlineData(nameof(UInt256.ShiftRight))]
    [InlineData(nameof(UInt256.ShiftRightArithmetic))]
    public void ShiftSingleSignature(string Name)
    {
        // Arrange: with an int count and a word value there is no implicit conversion that
        // lets a swapped call compile (UInt256.ShiftLeft(Value, 8) is error CS1503). A second
        // overload, or a word-typed count, would bring that hazard back, so the shape is pinned.
        var Methods = typeof(UInt256).GetMethods().Where(Method => Method.Name == Name).ToArray();

        // Act
        var Parameters = Methods.Single().GetParameters();

        // Assert
        Assert.Equal(["Shift", "Value"], Parameters.Select(Parameter => Parameter.Name));

        Assert.Equal([typeof(int), typeof(UInt256)], Parameters.Select(Parameter => Parameter.ParameterType));
    }

    [Theory(DisplayName = "A Stack Word Passed Through ToInt32Saturating Shifts As The EVM Defines.")]
    [InlineData("0", 0)]
    [InlineData("ff", 255)]
    [InlineData("100", 256)]
    [InlineData("7fffffff", int.MaxValue)]
    [InlineData("80000000", int.MaxValue)]
    [InlineData("10000000000000000", int.MaxValue)]
    [InlineData("10000000000000001", int.MaxValue)]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", int.MaxValue)]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", int.MaxValue)]
    public void ShiftStackWordCount(string Count, int ExpectedCount)
    {
        // Arrange: a count as the opcode pops it, and a value with both end bits set.
        var Popped = Word(Count);

        var Value = Word($"8{new string('0', 62)}1");

        var Bits = Number(Count);

        var ExpectedLeft = Bits >= 256 ? BigInteger.Zero : Wrap(Value.ToBigInteger() << (int)Bits);

        var ExpectedRight = Bits >= 256 ? BigInteger.Zero : Value.ToBigInteger() >> (int)Bits;

        var ExpectedArithmetic = Bits >= 256 ? Modulus - 1 : Wrap(Signed(Value.ToBigInteger()) >> (int)Bits);

        // Act
        var Converted = Popped.ToInt32Saturating();

        var Left = UInt256.ShiftLeft(Converted, Value);

        var Right = UInt256.ShiftRight(Converted, Value);

        var Arithmetic = UInt256.ShiftRightArithmetic(Converted, Value);

        // Assert
        Assert.Equal(ExpectedCount, Converted);

        Assert.Equal(ExpectedLeft, Left.ToBigInteger());

        Assert.Equal(ExpectedRight, Right.ToBigInteger());

        Assert.Equal(ExpectedArithmetic, Arithmetic.ToBigInteger());
    }

    [Fact(DisplayName = "Truncating A Huge Count Shifts By One, A Cast Throws, And The Saturating Conversion Shifts Everything Out.")]
    public void ShiftStackWordCastVersusSaturating()
    {
        // Arrange: 2^64 + 1 as a popped shift count. Its low 64 bits are 1.
        var Popped = Word((BigInteger.One << 64) + 1);

        var Value = UInt256.MaxValue;

        // Act
        var Careless = UInt256.ShiftLeft((int)Popped.ToUInt64(), Value);

        var Correct = UInt256.ShiftLeft(Popped.ToInt32Saturating(), Value);

        var CorrectArithmetic = UInt256.ShiftRightArithmetic(Popped.ToInt32Saturating(), Value);

        // Assert: truncation keeps the low bits and shifts by one; a cast refuses the count;
        // the EVM result is zero for SHL and all ones for SAR of a negative value.
        Assert.Throws<OverflowException>(() => UInt256.ShiftLeft((int)Popped, Value));

        Assert.Equal(Word(Modulus - 2), Careless);

        Assert.Equal(UInt256.Zero, Correct);

        Assert.Equal(UInt256.MaxValue, CorrectArithmetic);
    }

    [Fact(DisplayName = "A Literal Count Is Read As The Shift, Not The Value.")]
    public void ShiftLiteralCount()
    {
        // Arrange
        var Value = new UInt256(1);

        // Act: 1 shifted left by 8 is 256; 8 shifted left by 1 would be 16.
        var Shifted = UInt256.ShiftLeft(8, Value);

        // Assert
        Assert.Equal(new UInt256(256), Shifted);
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

        Assert.Equal(UInt256.Zero, UInt256.ShiftLeft(Huge.ToInt32Saturating(), MinusOne));

        Assert.Equal(UInt256.Zero, UInt256.ShiftRight(Huge.ToInt32Saturating(), MinusOne));

        Assert.Equal(UInt256.MaxValue, UInt256.ShiftRightArithmetic(Huge.ToInt32Saturating(), MinusOne));

        Assert.Equal(UInt256.Zero, UInt256.ShiftRightArithmetic(Huge.ToInt32Saturating(), Positive));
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
        // Assert: an EVM count is never negative, so a negative int is a caller's bug.
        Assert.Throws<ArgumentOutOfRangeException>(() => UInt256.ShiftLeft(Shift, UInt256.One));

        Assert.Throws<ArgumentOutOfRangeException>(() => UInt256.ShiftRight(Shift, UInt256.One));

        Assert.Throws<ArgumentOutOfRangeException>(() => UInt256.ShiftRightArithmetic(Shift, UInt256.MaxValue));
    }

    [Theory(DisplayName = "Shift Operators Mask A Negative Count Too.")]
    [InlineData(-1, 255)]
    [InlineData(-255, 1)]
    [InlineData(-256, 0)]
    [InlineData(int.MinValue, 0)]
    public void ShiftOperatorsNegativeCount(int Shift, int Equivalent)
    {
        // Arrange: a named shift rejects a negative count. The operators use its low eight bits.
        var Value = Word($"8{new string('0', 62)}1");

        // Assert
        Assert.Equal(Value << Equivalent, Value << Shift);

        Assert.Equal(Value >> Equivalent, Value >> Shift);

        Assert.Equal(Value >>> Equivalent, Value >>> Shift);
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
