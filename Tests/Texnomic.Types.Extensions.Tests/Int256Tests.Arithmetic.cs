namespace Texnomic.Types.Extensions.Tests;

public sealed partial class Int256Tests
{
    [Fact(DisplayName = "Addition, Subtraction And Multiplication Match BigInteger On Every Pair Of Edge Values, Checked And Unchecked.")]
    public void EdgeArithmetic()
    {
        foreach (var Left in Edges)
        {
            foreach (var Right in Edges)
                AssertArithmetic(Left, Right);
        }
    }

    [Theory(DisplayName = "Addition, Subtraction And Multiplication Match BigInteger On Random Operands, Checked And Unchecked.")]
    [InlineData(1101)]
    [InlineData(1102)]
    [InlineData(1103)]
    public void RandomArithmetic(int Seed)
    {
        // Arrange
        var Random = new Random(Seed);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
            AssertArithmetic(NextOperand(Random), NextOperand(Random));
    }

    [Fact(DisplayName = "Division And Remainder Match BigInteger On Every Pair Of Edge Values, Operators And Named Methods.")]
    public void EdgeDivision()
    {
        foreach (var Left in Edges)
        {
            foreach (var Right in Edges)
                AssertDivision(Left, Right);
        }
    }

    [Theory(DisplayName = "Division And Remainder Match BigInteger On Random Operands, Operators And Named Methods.")]
    [InlineData(1201)]
    [InlineData(1202)]
    [InlineData(1203)]
    public void RandomDivision(int Seed)
    {
        // Arrange
        var Random = new Random(Seed);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
            AssertDivision(NextOperand(Random), NextOperand(Random));
    }

    [Fact(DisplayName = "Division By Zero Throws From The Operators And Gives Zero From The Named Methods.")]
    public void DivisionByZero()
    {
        foreach (var Left in Edges)
        {
            // Arrange
            var Value = Make(Left);

            // Assert
            AssertThrows<DivideByZeroException>(() => Value / Int256.Zero, $"{Left} / 0");

            AssertThrows<DivideByZeroException>(() => Value % Int256.Zero, $"{Left} % 0");

            AssertEqual(0, Int256.Divide(Value, Int256.Zero), $"Divide({Left}, 0)");

            AssertEqual(0, Int256.Mod(Value, Int256.Zero), $"Mod({Left}, 0)");
        }
    }

    [Fact(DisplayName = "The Smallest Value Divided By Minus One Throws From The Operators As Int128 Does, And Wraps In The Named Methods.")]
    public void SmallestValueDividedByMinusOne()
    {
        // Arrange
        var Smallest = Int128.MinValue;

        var MinusOne = Int128.NegativeOne;

        // Assert: the built-in type this one follows.
        Assert.Throws<OverflowException>(() => Smallest / MinusOne);

        Assert.Throws<OverflowException>(() => Smallest % MinusOne);

        Assert.Throws<OverflowException>(() => unchecked(Smallest / MinusOne));

        // Assert: the same from this type, in either context.
        Assert.Throws<OverflowException>(() => Int256.MinValue / Int256.NegativeOne);

        Assert.Throws<OverflowException>(() => Int256.MinValue % Int256.NegativeOne);

        Assert.Throws<OverflowException>(() => unchecked(Int256.MinValue / Int256.NegativeOne));

        Assert.Throws<OverflowException>(() => checked(Int256.MinValue / Int256.NegativeOne));

        // Assert: the EVM rule from the named methods.
        Assert.Equal(Int256.MinValue, Int256.Divide(Int256.MinValue, Int256.NegativeOne));

        Assert.Equal(Int256.Zero, Int256.Mod(Int256.MinValue, Int256.NegativeOne));
    }

    [Theory(DisplayName = "Division Truncates Toward Zero And The Remainder Takes The Sign Of The Dividend.")]
    [InlineData(7, 2, 3, 1)]
    [InlineData(-7, 2, -3, -1)]
    [InlineData(7, -2, -3, 1)]
    [InlineData(-7, -2, 3, -1)]
    [InlineData(1, 2, 0, 1)]
    [InlineData(-1, 2, 0, -1)]
    [InlineData(-8, 2, -4, 0)]
    public void DivisionSignRules(long Left, long Right, long Quotient, long Remainder)
    {
        // Act
        Int256 Dividend = Left;

        Int256 Divisor = Right;

        // Assert
        Assert.Equal((Int256)Quotient, Dividend / Divisor);

        Assert.Equal((Int256)Remainder, Dividend % Divisor);

        Assert.Equal((Int256)Quotient, Int256.Divide(Dividend, Divisor));

        Assert.Equal((Int256)Remainder, Int256.Mod(Dividend, Divisor));
    }

    [Fact(DisplayName = "Negation, Increment, Decrement And Abs Match BigInteger On Every Edge Value, Checked And Unchecked.")]
    public void EdgeUnary()
    {
        foreach (var Number in Edges)
            AssertUnary(Number);
    }

    [Fact(DisplayName = "Negation, Increment, Decrement And Abs Match BigInteger On Random Operands, Checked And Unchecked.")]
    public void RandomUnary()
    {
        // Arrange
        var Random = new Random(1301);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
            AssertUnary(NextOperand(Random));
    }

    [Fact(DisplayName = "A Checked Product Is Rejected Exactly At The Signed Range, One Past Each End.")]
    public void CheckedProductBoundaries()
    {
        // Arrange: 2^127 * 2^128 is 2^255, one past the largest value; negated it is the smallest value.
        var Left = Make(BigInteger.One << 127);

        var Right = Make(BigInteger.One << 128);

        var Half = Make(BigInteger.One << 254);

        // Assert
        Assert.Throws<OverflowException>(() => checked(Left * Right));

        Assert.Equal(Int256.MinValue, checked(-Left * Right));

        Assert.Equal(Int256.MinValue, checked(Left * -Right));

        Assert.Throws<OverflowException>(() => checked(-Left * -Right));

        Assert.Throws<OverflowException>(() => checked(Half * 2));

        Assert.Equal(Int256.MinValue, checked(Half * -2));

        Assert.Throws<OverflowException>(() => checked(Int256.MinValue * Int256.NegativeOne));

        Assert.Equal(Int256.MinValue, checked(Int256.MinValue * Int256.One));

        Assert.Equal(Int256.MaxValue, checked(Int256.MaxValue * Int256.One));

        Assert.Equal(-Int256.MaxValue, checked(Int256.MaxValue * Int256.NegativeOne));

        Assert.Throws<OverflowException>(() => checked(Int256.MaxValue * 2));

        Assert.Throws<OverflowException>(() => checked(Int256.MinValue * Int256.MinValue));

        Assert.Equal(Int256.Zero, checked(Int256.MinValue * Int256.Zero));
    }

    private static void AssertArithmetic(BigInteger Left, BigInteger Right)
    {
        // Arrange
        var First = Make(Left);

        var Second = Make(Right);

        // Assert
        AssertOperation(Left + Right, () => unchecked(First + Second), () => checked(First + Second), () => Int256.Add(First, Second), $"{Left} + {Right}");

        AssertOperation(Left - Right, () => unchecked(First - Second), () => checked(First - Second), () => Int256.Subtract(First, Second), $"{Left} - {Right}");

        AssertOperation(Left * Right, () => unchecked(First * Second), () => checked(First * Second), () => Int256.Multiply(First, Second), $"{Left} * {Right}");
    }

    /// <summary>
    /// The unchecked operator and the named method must wrap; the checked operator must give
    /// the exact result when it fits and throw when it does not.
    /// </summary>
    private static void AssertOperation(BigInteger Exact, Func<Int256> Unchecked, Func<Int256> Checked, Func<Int256> Named, string What)
    {
        AssertEqual(Reduce(Exact), Unchecked(), $"unchecked {What}");

        AssertEqual(Reduce(Exact), Named(), $"named {What}");

        if (Fits(Exact))
            AssertEqual(Exact, Checked(), $"checked {What}");
        else
            AssertThrows<OverflowException>(Checked, $"checked {What}");
    }

    private static void AssertDivision(BigInteger Left, BigInteger Right)
    {
        if (Right.IsZero || (Left == Min && Right == BigInteger.MinusOne))
            return;

        // Arrange: BigInteger division truncates toward zero and its remainder takes the dividend's sign.
        var First = Make(Left);

        var Second = Make(Right);

        var Quotient = BigInteger.Divide(Left, Right);

        var Remainder = BigInteger.Remainder(Left, Right);

        // Assert
        AssertEqual(Quotient, First / Second, $"{Left} / {Right}");

        AssertEqual(Remainder, First % Second, $"{Left} % {Right}");

        AssertEqual(Quotient, checked(First / Second), $"checked {Left} / {Right}");

        AssertEqual(Quotient, Int256.Divide(First, Second), $"Divide({Left}, {Right})");

        AssertEqual(Remainder, Int256.Mod(First, Second), $"Mod({Left}, {Right})");
    }

    private static void AssertUnary(BigInteger Number)
    {
        // Arrange
        var Value = Make(Number);

        // Assert
        AssertOperation(-Number, () => unchecked(-Value), () => checked(-Value), () => Int256.Negate(Value), $"-({Number})");

        AssertOperation(Number + 1, () => unchecked(Increment(Value)), () => checked(CheckedIncrement(Value)), () => Int256.Add(Value, Int256.One), $"{Number}++");

        AssertOperation(Number - 1, () => unchecked(Decrement(Value)), () => checked(CheckedDecrement(Value)), () => Int256.Subtract(Value, Int256.One), $"{Number}--");

        AssertEqual(Number, +Value, $"+({Number})");

        if (Number == Min)
            AssertThrows<OverflowException>(() => Int256.Abs(Value), $"Abs({Number})");
        else
            AssertEqual(BigInteger.Abs(Number), Int256.Abs(Value), $"Abs({Number})");
    }

    private static Int256 Increment(Int256 Value)
    {
        unchecked
        {
            Value++;
        }

        return Value;
    }

    private static Int256 Decrement(Int256 Value)
    {
        unchecked
        {
            Value--;
        }

        return Value;
    }

    private static Int256 CheckedIncrement(Int256 Value)
    {
        checked
        {
            Value++;
        }

        return Value;
    }

    private static Int256 CheckedDecrement(Int256 Value)
    {
        checked
        {
            Value--;
        }

        return Value;
    }
}
