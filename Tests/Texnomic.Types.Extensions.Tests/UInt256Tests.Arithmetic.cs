namespace Texnomic.Types.Extensions.Tests;

public sealed partial class UInt256Tests
{
    [Theory(DisplayName = "Add Wraps Modulo 2^256.")]
    [MemberData(nameof(EdgePairs))]
    public void AddWraps(string Left, string Right)
    {
        // Arrange
        var Expected = Wrap(Number(Left) + Number(Right));

        // Act
        var Named = UInt256.Add(Word(Left), Word(Right));

        var Operator = Word(Left) + Word(Right);

        // Assert
        Assert.Equal(Expected, Named.ToBigInteger());

        Assert.Equal(Expected, Operator.ToBigInteger());
    }

    [Theory(DisplayName = "Subtract Wraps Modulo 2^256.")]
    [MemberData(nameof(EdgePairs))]
    public void SubtractWraps(string Left, string Right)
    {
        // Arrange
        var Expected = Wrap(Number(Left) - Number(Right));

        // Act
        var Named = UInt256.Subtract(Word(Left), Word(Right));

        var Operator = Word(Left) - Word(Right);

        // Assert
        Assert.Equal(Expected, Named.ToBigInteger());

        Assert.Equal(Expected, Operator.ToBigInteger());
    }

    [Theory(DisplayName = "Multiply Keeps The Low 256 Bits.")]
    [MemberData(nameof(EdgePairs))]
    public void MultiplyWraps(string Left, string Right)
    {
        // Arrange
        var Expected = Wrap(Number(Left) * Number(Right));

        // Act
        var Named = UInt256.Multiply(Word(Left), Word(Right));

        var Operator = Word(Left) * Word(Right);

        // Assert
        Assert.Equal(Expected, Named.ToBigInteger());

        Assert.Equal(Expected, Operator.ToBigInteger());
    }

    [Fact(DisplayName = "The Largest Value Plus One Is Zero.")]
    public void AddOverflow()
    {
        // Act
        var Sum = UInt256.MaxValue + UInt256.One;

        // Assert
        Assert.Equal(UInt256.Zero, Sum);
    }

    [Fact(DisplayName = "Zero Minus One Is The Largest Value.")]
    public void SubtractUnderflow()
    {
        // Act
        var Difference = UInt256.Zero - UInt256.One;

        // Assert
        Assert.Equal(UInt256.MaxValue, Difference);
    }

    [Fact(DisplayName = "The Largest Value Squared Wraps To One.")]
    public void MultiplyOverflow()
    {
        // Act
        var Product = UInt256.MaxValue * UInt256.MaxValue;

        // Assert
        Assert.Equal(UInt256.One, Product);
    }

    [Fact(DisplayName = "Increment And Decrement Wrap At The Ends Of The Range.")]
    public void IncrementDecrementWrap()
    {
        // Arrange
        var Top = UInt256.MaxValue;

        var Bottom = UInt256.Zero;

        // Act
        Top++;

        Bottom--;

        // Assert
        Assert.Equal(UInt256.Zero, Top);

        Assert.Equal(UInt256.MaxValue, Bottom);
    }

    [Theory(DisplayName = "Negate Is The Two's Complement.")]
    [MemberData(nameof(Edges))]
    public void NegateTwosComplement(string Value)
    {
        // Arrange
        var Expected = Wrap(-Number(Value));

        // Act
        var Named = UInt256.Negate(Word(Value));

        var Operator = -Word(Value);

        // Assert
        Assert.Equal(Expected, Named.ToBigInteger());

        Assert.Equal(Expected, Operator.ToBigInteger());
    }

    [Theory(DisplayName = "Divide And Mod Follow The EVM, With Zero For A Zero Divisor.")]
    [MemberData(nameof(EdgePairs))]
    public void DivideMod(string Left, string Right)
    {
        // Arrange
        var Divisor = Number(Right);

        var ExpectedQuotient = Divisor.IsZero
            ? BigInteger.Zero
            : Number(Left) / Divisor;

        var ExpectedRemainder = Divisor.IsZero
            ? BigInteger.Zero
            : Number(Left) % Divisor;

        // Act
        var Quotient = UInt256.Divide(Word(Left), Word(Right));

        var Remainder = UInt256.Mod(Word(Left), Word(Right));

        // Assert
        Assert.Equal(ExpectedQuotient, Quotient.ToBigInteger());

        Assert.Equal(ExpectedRemainder, Remainder.ToBigInteger());
    }

    [Theory(DisplayName = "Division Operators Match Divide And Mod For A Non-Zero Divisor.")]
    [MemberData(nameof(EdgePairsWithDivisor))]
    public void DivisionOperators(string Left, string Right)
    {
        // Arrange
        var Divisor = Number(Right);

        // Act
        var Quotient = Word(Left) / Word(Right);

        var Remainder = Word(Left) % Word(Right);

        var (PairQuotient, PairRemainder) = UInt256.DivRem(Word(Left), Word(Right));

        // Assert
        Assert.Equal(Number(Left) / Divisor, Quotient.ToBigInteger());

        Assert.Equal(Number(Left) % Divisor, Remainder.ToBigInteger());

        Assert.Equal(Quotient, PairQuotient);

        Assert.Equal(Remainder, PairRemainder);
    }

    [Theory(DisplayName = "Division Operators Throw On A Zero Divisor.")]
    [MemberData(nameof(Edges))]
    public void DivisionOperatorsThrow(string Value)
    {
        // Arrange
        var Dividend = Word(Value);

        // Assert
        Assert.Throws<DivideByZeroException>(() => Dividend / UInt256.Zero);

        Assert.Throws<DivideByZeroException>(() => Dividend % UInt256.Zero);

        Assert.Throws<DivideByZeroException>(() => UInt256.DivRem(Dividend, UInt256.Zero));
    }

    [Theory(DisplayName = "Division Corrects An Overestimated Quotient Digit.")]
    [InlineData("80000000000000000000000300000000000000000000000000000000", "200000000000000000000001")]
    [InlineData("80000000fffffffe0000000000000000000000000000000000000000", "80000000ffffffff")]
    [InlineData("7fff00008000000000000000000000000000000000000000000000000000", "80000000000000000001")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "ffffffffffffffffffffffffffffffff00000000000000000000000000000001")]
    [InlineData("fffffffffffffffffffffffffffffffe00000000000000000000000000000000", "80000000000000000000000000000000ffffffffffffffffffffffffffffffff")]
    public void DivideAddBack(string Left, string Right)
    {
        // Arrange: operands from Hacker's Delight (divmnu) and Knuth 4.3.1 that force the
        // quotient-digit correction loop and the add-back step of long division. The first
        // three dividends are scaled by 2^128 so they are too wide for the 128-bit fast path.
        var Dividend = Number(Left);

        var Divisor = Number(Right);

        // Act
        var Quotient = UInt256.Divide(Word(Left), Word(Right));

        var Remainder = UInt256.Mod(Word(Left), Word(Right));

        // Assert
        Assert.Equal(Dividend / Divisor, Quotient.ToBigInteger());

        Assert.Equal(Dividend % Divisor, Remainder.ToBigInteger());
    }

    [Theory(DisplayName = "Exp Is Wrapping Square And Multiply.")]
    [MemberData(nameof(EdgePairs))]
    public void ExpWraps(string Base, string Exponent)
    {
        // Arrange
        var Expected = BigInteger.ModPow(Number(Base), Number(Exponent), Modulus);

        // Act
        var Power = UInt256.Exp(Word(Base), Word(Exponent));

        // Assert
        Assert.Equal(Expected, Power.ToBigInteger());
    }

    [Theory(DisplayName = "Exp Matches Hand-Computed Powers.")]
    [InlineData("0", "0", "1")]
    [InlineData("0", "5", "0")]
    [InlineData("3", "5", "f3")]
    [InlineData("a", "12", "de0b6b3a7640000")]
    [InlineData("2", "ff", "8000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("2", "100", "0")]
    public void ExpKnownAnswers(string Base, string Exponent, string Expected)
    {
        // Act: the fourth row is 10^18, the number of wei in one ether.
        var Power = UInt256.Exp(Word(Base), Word(Exponent));

        // Assert
        Assert.Equal(Word(Expected), Power);
    }

    [Theory(DisplayName = "AddMod Reduces The Full 257-Bit Sum.")]
    [MemberData(nameof(EdgeTriples))]
    public void AddModFullWidth(string Left, string Right, string Modulo)
    {
        // Arrange
        var Divisor = Number(Modulo);

        var Expected = Divisor.IsZero
            ? BigInteger.Zero
            : (Number(Left) + Number(Right)) % Divisor;

        // Act
        var Result = UInt256.AddMod(Word(Left), Word(Right), Word(Modulo));

        // Assert
        Assert.Equal(Expected, Result.ToBigInteger());
    }

    [Theory(DisplayName = "MulMod Reduces The Full 512-Bit Product.")]
    [MemberData(nameof(EdgeTriples))]
    public void MulModFullWidth(string Left, string Right, string Modulo)
    {
        // Arrange
        var Divisor = Number(Modulo);

        var Expected = Divisor.IsZero
            ? BigInteger.Zero
            : Number(Left) * Number(Right) % Divisor;

        // Act
        var Result = UInt256.MulMod(Word(Left), Word(Right), Word(Modulo));

        // Assert
        Assert.Equal(Expected, Result.ToBigInteger());
    }

    [Fact(DisplayName = "AddMod Does Not Wrap The Sum Before Reducing.")]
    public void AddModNoWrap()
    {
        // Arrange: (2^256 - 1) + 1 = 2^256, and 2^256 mod 7 = 2. A wrapped sum would give 0.
        var Seven = new UInt256(7);

        // Act
        var Result = UInt256.AddMod(UInt256.MaxValue, UInt256.One, Seven);

        // Assert
        Assert.Equal(new UInt256(2), Result);
    }

    [Fact(DisplayName = "Operators Wrap Before A Remainder, So Ported BigInteger Code Must Call AddMod And MulMod.")]
    public void OperatorsWrapBeforeRemainder()
    {
        // Arrange: with BigInteger, (A + B) % C and (A * B) % C are exact. With UInt256 the sum
        // and the product wrap at 2^256 first, and the remainder of the wrapped value differs.
        var Largest = UInt256.MaxValue;

        var Seven = new UInt256(7);

        var Twelve = new UInt256(12);

        var Exact = ((Modulus - 1) + 1) % 7;

        var ExactProduct = (Modulus - 1) * (Modulus - 1) % 12;

        // Act
        var WrappedSum = (Largest + UInt256.One) % Seven;

        var WrappedProduct = Largest * Largest % Twelve;

        // Assert
        Assert.NotEqual(Exact, WrappedSum.ToBigInteger());

        Assert.Equal(Exact, UInt256.AddMod(Largest, UInt256.One, Seven).ToBigInteger());

        Assert.NotEqual(ExactProduct, WrappedProduct.ToBigInteger());

        Assert.Equal(ExactProduct, UInt256.MulMod(Largest, Largest, Twelve).ToBigInteger());
    }

    [Fact(DisplayName = "MulMod Does Not Wrap The Product Before Reducing.")]
    public void MulModNoWrap()
    {
        // Arrange: 2^256 - 1 = 3 (mod 12), so its square is 9 (mod 12). A wrapped product,
        // which is 1, would give 1.
        var Twelve = new UInt256(12);

        // Act
        var Result = UInt256.MulMod(UInt256.MaxValue, UInt256.MaxValue, Twelve);

        // Assert
        Assert.Equal(new UInt256(9), Result);
    }

    [Fact(DisplayName = "MulMod Squares The secp256k1 Generator X Coordinate Modulo The Field Prime.")]
    public void MulModSecp256k1()
    {
        // Arrange: the secp256k1 field prime and generator x coordinate (SEC 2, section 2.4.1).
        const string Prime = "fffffffffffffffffffffffffffffffffffffffffffffffffffffffefffffc2f";

        const string GeneratorX = "79be667ef9dcbbac55a06295ce870b07029bfcdb2dce28d959f2815b16f81798";

        var Expected = Number(GeneratorX) * Number(GeneratorX) % Number(Prime);

        // Act
        var Result = UInt256.MulMod(Word(GeneratorX), Word(GeneratorX), Word(Prime));

        // Assert
        Assert.Equal(Expected, Result.ToBigInteger());
    }

    [Theory(DisplayName = "AddMod Corrects An Overestimated Quotient Digit On The 257-Bit Sum.")]
    [InlineData("743ba30f800000010000000080000001fffffffe8000000103bf26d800000002", "fffffffefffffffefffffffe00000001fffffffffffffffffffffffefffffffe", "800000008000000080000000")]
    [InlineData("7fffffff7fffffff00000001000000018d45fc9ffffffffe000000007fffffff", "ffffffff00000002ffffffff800000010000000200000001d59eaf2fffffffff", "20000000200000002")]
    public void AddModAddBack(string Left, string Right, string Modulo)
    {
        // Arrange: operands found by search whose sum is 2^256 or more, so the division runs on
        // a nine-word dividend, and whose long division takes the add-back step.
        var Expected = (Number(Left) + Number(Right)) % Number(Modulo);

        // Act
        var Result = UInt256.AddMod(Word(Left), Word(Right), Word(Modulo));

        // Assert
        Assert.True(Number(Left) + Number(Right) >= Modulus);

        Assert.Equal(Expected, Result.ToBigInteger());
    }

    [Theory(DisplayName = "MulMod Corrects An Overestimated Quotient Digit On The 512-Bit Product.")]
    [InlineData("80000001000000006e4a269be3ae7daf7fffffff8000000100000001ffffffff", "800000007ffffffffffffffe800000010000000076c14aa800000000ffffffff", "8000000080000000ffffffff000000009fdc27d8")]
    [InlineData("7fffffffffffffff000000010000000200000000fffffffe000000007fffffff", "8000000080000001800000017fffffff05479201fffffffe800000007fffffff", "800000010000000080000000")]
    public void MulModAddBack(string Left, string Right, string Modulo)
    {
        // Arrange: operands found by search whose product is 2^256 or more, so the division
        // runs on a sixteen-word dividend, and whose long division takes the add-back step.
        var Expected = Number(Left) * Number(Right) % Number(Modulo);

        // Act
        var Result = UInt256.MulMod(Word(Left), Word(Right), Word(Modulo));

        // Assert
        Assert.True(Number(Left) * Number(Right) >= Modulus);

        Assert.Equal(Expected, Result.ToBigInteger());
    }

    [Fact(DisplayName = "Checked Operators Throw Where The Unchecked Ones Wrap.")]
    public void CheckedOperatorsThrow()
    {
        // Arrange
        var Largest = UInt256.MaxValue;

        var Smallest = UInt256.Zero;

        var Half = Word(SignBit);

        // Assert
        Assert.Throws<OverflowException>(() => checked(Largest + UInt256.One));

        Assert.Throws<OverflowException>(() => checked(Smallest - UInt256.One));

        Assert.Throws<OverflowException>(() => checked(Half * new UInt256(2)));

        Assert.Throws<OverflowException>(() => checked(-UInt256.One));

        Assert.Throws<OverflowException>(() => checked(++Largest));

        Assert.Throws<OverflowException>(() => checked(--Smallest));

        Assert.Equal(UInt256.Zero, unchecked(Largest + UInt256.One));

        Assert.Equal(UInt256.MaxValue, unchecked(Smallest - UInt256.One));

        Assert.Equal(UInt256.Zero, unchecked(Half * new UInt256(2)));

        Assert.Equal(UInt256.MaxValue, unchecked(-UInt256.One));
    }

    [Theory(DisplayName = "Checked Operators Agree With BigInteger Whenever The Result Fits.")]
    [MemberData(nameof(EdgePairs))]
    public void CheckedOperatorsInRange(string Left, string Right)
    {
        // Arrange
        var Sum = Number(Left) + Number(Right);

        var Difference = Number(Left) - Number(Right);

        var Product = Number(Left) * Number(Right);

        // Assert: each operator either gives the exact result or reports that it does not fit.
        if (Sum < Modulus)
            Assert.Equal(Sum, checked(Word(Left) + Word(Right)).ToBigInteger());
        else
            Assert.Throws<OverflowException>(() => checked(Word(Left) + Word(Right)));

        if (Difference.Sign >= 0)
            Assert.Equal(Difference, checked(Word(Left) - Word(Right)).ToBigInteger());
        else
            Assert.Throws<OverflowException>(() => checked(Word(Left) - Word(Right)));

        if (Product < Modulus)
            Assert.Equal(Product, checked(Word(Left) * Word(Right)).ToBigInteger());
        else
            Assert.Throws<OverflowException>(() => checked(Word(Left) * Word(Right)));
    }

    [Fact(DisplayName = "Checked Negation, Increment And Decrement Pass Values That Fit.")]
    public void CheckedUnaryInRange()
    {
        // Arrange
        var Low = UInt256.Zero;

        var High = UInt256.MaxValue;

        // Act
        var Negated = checked(-UInt256.Zero);

        checked
        {
            Low++;

            High--;
        }

        // Assert
        Assert.Equal(UInt256.Zero, Negated);

        Assert.Equal(UInt256.One, Low);

        Assert.Equal(Word(Modulus - 2), High);
    }

    [Fact(DisplayName = "Named EVM Methods Return Wrapped Results When Called From A Checked Block.")]
    public void NamedMethodsCalledFromChecked()
    {
        // A caller's checked block does not reach inside a method, so this pins only that the
        // named methods do not opt into overflow checking themselves. That they also wrap when
        // the library is compiled with overflow checking on is verified by building it that
        // way; see docs/decisions/0001-uint256.md.

        // Act
        checked
        {
            var Sum = UInt256.Add(UInt256.MaxValue, UInt256.One);

            var Difference = UInt256.Subtract(UInt256.Zero, UInt256.One);

            var Product = UInt256.Multiply(UInt256.MaxValue, UInt256.MaxValue);

            var Negation = UInt256.Negate(UInt256.One);

            // Assert
            Assert.Equal(UInt256.Zero, Sum);

            Assert.Equal(UInt256.MaxValue, Difference);

            Assert.Equal(UInt256.One, Product);

            Assert.Equal(UInt256.MaxValue, Negation);
        }
    }

    [Theory(DisplayName = "Divide And Mod Take Every Branch Of Long Division On 64-Bit Limbs.")]
    [InlineData("800000000000000000000000000000000000000000000000ffffffffffffffff", "80000000000000000000000000000000fffffffffffffffe0000000000000000")]
    [InlineData("fffffffffffffffe000000000000000200000000000000010000000000000000", "7fffffffffffffff000000000000000100000000000000020000000000000001")]
    [InlineData("fffffffffffffffffffffffffffffffefffffffffffffffe0000000000000000", "fffffffffffffffffffffffffffffffeffffffffffffffff")]
    [InlineData("ffffffffffffffff7fffffffffffffff8000000000000000c001138a38ee5e40", "fffffffffffffffffffffffffffffffe0000000000000001")]
    [InlineData("8000000000000001000000000000000000000000000000000000000000000001", "8000000000000001000000000000000080000000000000010000000000000000")]
    [InlineData("800000000000000180000000000000017fffffffffffffff0000000000000001", "27fffffffffffffffffffffffffffffff")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "8000000000000001")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "3")]
    public void DivideLongDivisionBranches(string Left, string Right)
    {
        // Arrange: operands found by simulating the division. In order: two that take the
        // add-back step, two where the remainder's top limb equals the divisor's so the estimate
        // starts at the largest limb, one with a single quotient limb that still adds back, one
        // that lowers the estimate in the correction loop, and two with a one-limb divisor.
        var Dividend = Number(Left);

        var Divisor = Number(Right);

        // Act
        var Quotient = UInt256.Divide(Word(Left), Word(Right));

        var Remainder = UInt256.Mod(Word(Left), Word(Right));

        // Assert
        Assert.Equal(Dividend / Divisor, Quotient.ToBigInteger());

        Assert.Equal(Dividend % Divisor, Remainder.ToBigInteger());
    }

    [Theory(DisplayName = "AddMod Takes Every Branch Of Long Division On A Five-Limb Sum.")]
    [InlineData("ffffffffffffffffffffffffffffffff8000000000000001f4c984f4a517d465", "fffffffffffffffefffffffffffffffe7f73d49650045660", "100000000000000020000000000000001c3a6da92aeed4c41")]
    [InlineData("fffffffffffffffefffffffffffffffeda657a26ab4750fbcd4a7cb9bef105f7", "1fffffffffffffffe00000000000000010000000000000000", "80000000000000018000000000000001b903f302aca58190")]
    [InlineData("800000000000000180000000000000007fffffffffffffffadce0b6662b3ef1e", "fffffffffffffffefffffffffffffffe0000000000000000e9dc344af26bcf21", "10000000000000001")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "8000000000000001")]
    public void AddModLongDivisionBranches(string Left, string Right, string Modulo)
    {
        // Arrange: the sum is 2^256 or more in every row. Two rows take the add-back step, one
        // has the remainder's top limb equal to the divisor's, and one has a one-limb modulus.
        var Expected = (Number(Left) + Number(Right)) % Number(Modulo);

        // Act
        var Result = UInt256.AddMod(Word(Left), Word(Right), Word(Modulo));

        // Assert
        Assert.True(Number(Left) + Number(Right) >= Modulus);

        Assert.Equal(Expected, Result.ToBigInteger());
    }

    [Theory(DisplayName = "MulMod Takes Every Branch Of Long Division On An Eight-Limb Product.")]
    [InlineData("fffffffffffffffe0000000000000002ffffffffffffffffb69f45dd4d6fd50a", "8000000000000000ffffffffffffffff00000000000000008000000000000001", "fffffffffffffffe0000000000000001a132a39d3683d669")]
    [InlineData("ffffffffffffffff7fffffffffffffff80000000000000008000000000000000", "8000000000000000000000000000000200000000000000007fffffffffffffff", "1ffffffffffffffffffffffffffffffff")]
    [InlineData("ffffffffffffffff288e4ea63d880b92d692d8a6bb3b1a908000000000000000", "8000000000000001ffffffffffffffff7fffffffffffffff0000000000000002", "8000000000000001fffffffffffffffe")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "8000000000000001")]
    public void MulModLongDivisionBranches(string Left, string Right, string Modulo)
    {
        // Arrange: the product is 2^256 or more in every row. Two rows take the add-back step,
        // one has the remainder's top limb equal to the divisor's, and one has a one-limb modulus.
        var Expected = Number(Left) * Number(Right) % Number(Modulo);

        // Act
        var Result = UInt256.MulMod(Word(Left), Word(Right), Word(Modulo));

        // Assert
        Assert.True(Number(Left) * Number(Right) >= Modulus);

        Assert.Equal(Expected, Result.ToBigInteger());
    }

    [Theory(DisplayName = "MulDiv And MulDivRoundingUp Divide The Full Product, Or Report Why They Cannot.")]
    [MemberData(nameof(EdgeTriples))]
    public void MulDivFullWidth(string Left, string Right, string Denominator)
    {
        // Assert: one check per rounding direction against BigInteger.
        AssertMulDiv(Word(Left), Word(Right), Word(Denominator));
    }

    [Theory(DisplayName = "MulDiv Matches Hand-Computed Fixed-Point Results.")]
    [InlineData("100000000000000000000000000000000", "100000000000000000000000000000000", "100000000000000000000000000000000", "100000000000000000000000000000000")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    [InlineData("de0b6b3a7640000", "de0b6b3a7640000", "de0b6b3a7640000", "de0b6b3a7640000")]
    [InlineData("7", "3", "2", "a")]
    [InlineData("0", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "1", "0")]
    public void MulDivKnownAnswers(string Left, string Right, string Denominator, string Expected)
    {
        // Act: the first row is 2^128 * 2^128 / 2^128, the Q128 fixed-point identity; the third
        // is one ether times one ether over one ether; the fourth is 21 / 2 rounded down.
        var Quotient = UInt256.MulDiv(Word(Left), Word(Right), Word(Denominator));

        // Assert
        Assert.Equal(Word(Expected), Quotient);
    }

    [Fact(DisplayName = "MulDivRoundingUp Rounds A Fraction Up And Leaves An Exact Quotient Alone.")]
    public void MulDivRoundingUpDirection()
    {
        // Arrange
        var Seven = new UInt256(7);

        var Three = new UInt256(3);

        // Assert: 21 / 2 is 10.5; 21 / 7 is exactly 3.
        Assert.Equal(new UInt256(10), UInt256.MulDiv(Seven, Three, new UInt256(2)));

        Assert.Equal(new UInt256(11), UInt256.MulDivRoundingUp(Seven, Three, new UInt256(2)));

        Assert.Equal(Three, UInt256.MulDiv(Seven, Three, Seven));

        Assert.Equal(Three, UInt256.MulDivRoundingUp(Seven, Three, Seven));
    }

    [Fact(DisplayName = "MulDiv Throws On A Zero Denominator, Unlike The EVM Opcode Methods.")]
    public void MulDivZeroDenominator()
    {
        // Assert
        Assert.Throws<DivideByZeroException>(() => UInt256.MulDiv(UInt256.One, UInt256.One, UInt256.Zero));

        Assert.Throws<DivideByZeroException>(() => UInt256.MulDivRoundingUp(UInt256.One, UInt256.One, UInt256.Zero));
    }

    [Fact(DisplayName = "MulDiv Throws When The Quotient Needs More Than 256 Bits.")]
    public void MulDivOverflow()
    {
        // Arrange: (2^256 - 1)^2 / (2^256 - 2) is 2^256, one more than fits.
        var Largest = UInt256.MaxValue;

        var NextLargest = Word(Modulus - 2);

        // Assert
        Assert.Throws<OverflowException>(() => UInt256.MulDiv(Largest, Largest, NextLargest));

        Assert.Throws<OverflowException>(() => UInt256.MulDiv(Largest, new UInt256(2), UInt256.One));
    }

    [Fact(DisplayName = "MulDivRoundingUp Throws When Only The Rounding Pushes The Quotient Past 256 Bits.")]
    public void MulDivRoundingUpOverflow()
    {
        // Arrange: (2^256 - 2) * (2^255 + 6) = (2^256 - 1) * (2^255 + 5) + (2^255 - 7), so the
        // quotient by 2^255 + 5 is exactly the largest word with a non-zero remainder.
        var Left = Word(Modulus - 2);

        var Right = Word(SignBit + 6);

        var Denominator = Word(SignBit + 5);

        // Act
        var Floor = UInt256.MulDiv(Left, Right, Denominator);

        // Assert
        Assert.Equal(UInt256.MaxValue, Floor);

        Assert.Throws<OverflowException>(() => UInt256.MulDivRoundingUp(Left, Right, Denominator));
    }

    /// <summary>
    /// Checks both rounding directions against <see cref="BigInteger"/>: the exact value when
    /// it fits, and the documented exception when the denominator is zero or the result does not fit.
    /// </summary>
    private static void AssertMulDiv(UInt256 Left, UInt256 Right, UInt256 Denominator)
    {
        var Divisor = Denominator.ToBigInteger();

        if (Divisor.IsZero)
        {
            Assert.Throws<DivideByZeroException>(() => UInt256.MulDiv(Left, Right, Denominator));

            Assert.Throws<DivideByZeroException>(() => UInt256.MulDivRoundingUp(Left, Right, Denominator));

            return;
        }

        var Product = Left.ToBigInteger() * Right.ToBigInteger();

        var Floor = BigInteger.DivRem(Product, Divisor, out var Rest);

        var Ceiling = Rest.IsZero
            ? Floor
            : Floor + 1;

        if (Floor < Modulus)
            Assert.Equal(Floor, UInt256.MulDiv(Left, Right, Denominator).ToBigInteger());
        else
            Assert.Throws<OverflowException>(() => UInt256.MulDiv(Left, Right, Denominator));

        if (Ceiling < Modulus)
            Assert.Equal(Ceiling, UInt256.MulDivRoundingUp(Left, Right, Denominator).ToBigInteger());
        else
            Assert.Throws<OverflowException>(() => UInt256.MulDivRoundingUp(Left, Right, Denominator));
    }
}
