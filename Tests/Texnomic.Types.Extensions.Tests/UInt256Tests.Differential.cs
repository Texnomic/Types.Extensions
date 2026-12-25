namespace Texnomic.Types.Extensions.Tests;

/// <summary>
/// Randomised differential tests: every operation is run on thousands of operand sets from a
/// fixed seed and compared with <see cref="BigInteger"/> arithmetic reduced modulo 2^256.
/// </summary>
public sealed partial class UInt256Tests
{
    private const int Seed = 20261225;

    private const int Iterations = 5000;

    /// <summary>
    /// 32-bit words that sit on the carry, borrow and quotient-estimate boundaries of
    /// multi-word arithmetic. Purely random words almost never reach them.
    /// </summary>
    private static readonly uint[] BoundaryWords = [0, 1, 2, 0x7FFFFFFF, 0x80000000, 0x80000001, 0xFFFFFFFE, 0xFFFFFFFF];

    [Fact(DisplayName = "Add Matches BigInteger On Random Operands.")]
    public void DifferentialAdd()
        => Differential("Add", UInt256.Add, (Left, Right) => Wrap(Left + Right));

    [Fact(DisplayName = "Subtract Matches BigInteger On Random Operands.")]
    public void DifferentialSubtract()
        => Differential("Subtract", UInt256.Subtract, (Left, Right) => Wrap(Left - Right));

    [Fact(DisplayName = "Multiply Matches BigInteger On Random Operands.")]
    public void DifferentialMultiply()
        => Differential("Multiply", UInt256.Multiply, (Left, Right) => Wrap(Left * Right));

    [Fact(DisplayName = "Divide Matches BigInteger On Random Operands.")]
    public void DifferentialDivide()
        => Differential("Divide", UInt256.Divide, (Left, Right) => Right.IsZero ? BigInteger.Zero : Left / Right);

    [Fact(DisplayName = "Mod Matches BigInteger On Random Operands.")]
    public void DifferentialMod()
        => Differential("Mod", UInt256.Mod, (Left, Right) => Right.IsZero ? BigInteger.Zero : Left % Right);

    [Fact(DisplayName = "SignedDivide Matches BigInteger On Random Operands.")]
    public void DifferentialSignedDivide()
        => Differential(
            "SignedDivide",
            UInt256.SignedDivide,
            (Left, Right) => Right.IsZero ? BigInteger.Zero : Wrap(BigInteger.Divide(Signed(Left), Signed(Right))));

    [Fact(DisplayName = "SignedMod Matches BigInteger On Random Operands.")]
    public void DifferentialSignedMod()
        => Differential(
            "SignedMod",
            UInt256.SignedMod,
            (Left, Right) => Right.IsZero ? BigInteger.Zero : Wrap(BigInteger.Remainder(Signed(Left), Signed(Right))));

    [Fact(DisplayName = "Exp Matches BigInteger On Random Operands.")]
    public void DifferentialExp()
        => Differential("Exp", UInt256.Exp, (Left, Right) => BigInteger.ModPow(Left, Right, Modulus));

    [Fact(DisplayName = "And, Or And Xor Match BigInteger On Random Operands.")]
    public void DifferentialBitwise()
    {
        Differential("And", UInt256.And, (Left, Right) => Left & Right);

        Differential("Or", UInt256.Or, (Left, Right) => Left | Right);

        Differential("Xor", UInt256.Xor, (Left, Right) => Left ^ Right);

        Differential("Not", (Left, _) => UInt256.Not(Left), (Left, _) => Modulus - 1 - Left);
    }

    [Fact(DisplayName = "AddMod Matches BigInteger On Random Operands.")]
    public void DifferentialAddMod()
    {
        // Arrange
        var Random = new Random(Seed);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Left, LeftNumber) = NextOperand(Random);

            var (Right, RightNumber) = NextOperand(Random);

            var (Modulo, ModuloNumber) = NextOperand(Random);

            var Expected = ModuloNumber.IsZero
                ? BigInteger.Zero
                : (LeftNumber + RightNumber) % ModuloNumber;

            // Act
            var Actual = UInt256.AddMod(Left, Right, Modulo);

            // Assert
            if (Actual.ToBigInteger() != Expected)
                Assert.Fail($"AddMod({Left}, {Right}, {Modulo}) gave {Actual}, expected 0x{Expected:x}.");
        }
    }

    [Fact(DisplayName = "MulMod Matches BigInteger On Random Operands.")]
    public void DifferentialMulMod()
    {
        // Arrange
        var Random = new Random(Seed);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Left, LeftNumber) = NextOperand(Random);

            var (Right, RightNumber) = NextOperand(Random);

            var (Modulo, ModuloNumber) = NextOperand(Random);

            var Expected = ModuloNumber.IsZero
                ? BigInteger.Zero
                : LeftNumber * RightNumber % ModuloNumber;

            // Act
            var Actual = UInt256.MulMod(Left, Right, Modulo);

            // Assert
            if (Actual.ToBigInteger() != Expected)
                Assert.Fail($"MulMod({Left}, {Right}, {Modulo}) gave {Actual}, expected 0x{Expected:x}.");
        }
    }

    [Fact(DisplayName = "Shifts Match BigInteger On Random Operands And Counts.")]
    public void DifferentialShifts()
    {
        // Arrange
        var Random = new Random(Seed);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Value, Number) = NextOperand(Random);

            var Shift = Random.Next(0, 300);

            // Act
            var Left = UInt256.ShiftLeft(Value, Shift);

            var Right = UInt256.ShiftRight(Value, Shift);

            var Arithmetic = UInt256.ShiftRightArithmetic(Value, Shift);

            // Assert
            if (Left.ToBigInteger() != Wrap(Number << Shift))
                Assert.Fail($"ShiftLeft({Value}, {Shift}) gave {Left}.");

            if (Right.ToBigInteger() != Number >> Shift)
                Assert.Fail($"ShiftRight({Value}, {Shift}) gave {Right}.");

            if (Arithmetic.ToBigInteger() != Wrap(Signed(Number) >> Shift))
                Assert.Fail($"ShiftRightArithmetic({Value}, {Shift}) gave {Arithmetic}.");
        }
    }

    [Fact(DisplayName = "SignExtend Matches The Yellow Paper Definition On Random Operands.")]
    public void DifferentialSignExtend()
    {
        // Arrange
        var Random = new Random(Seed);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Value, Number) = NextOperand(Random);

            var ByteIndex = Random.Next(0, 40);

            // Act
            var Actual = UInt256.SignExtend(ByteIndex, Value);

            // Assert
            if (Actual.ToBigInteger() != ExtendSign(Number, ByteIndex))
                Assert.Fail($"SignExtend({ByteIndex}, {Value}) gave {Actual}.");
        }
    }

    [Fact(DisplayName = "Comparisons Match BigInteger On Random Operands.")]
    public void DifferentialComparison()
    {
        // Arrange
        var Random = new Random(Seed);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Left, LeftNumber) = NextOperand(Random);

            var (Right, RightNumber) = NextOperand(Random);

            // Act
            var Order = Math.Sign(Left.CompareTo(Right));

            var SignedLess = UInt256.SignedLessThan(Left, Right);

            var SignedGreater = UInt256.SignedGreaterThan(Left, Right);

            // Assert
            if (Order != LeftNumber.CompareTo(RightNumber))
                Assert.Fail($"CompareTo({Left}, {Right}) gave {Order}.");

            if ((Left < Right) != (LeftNumber < RightNumber) || (Left == Right) != (LeftNumber == RightNumber))
                Assert.Fail($"Operators disagree with BigInteger for {Left} and {Right}.");

            if (SignedLess != (Signed(LeftNumber) < Signed(RightNumber)))
                Assert.Fail($"SignedLessThan({Left}, {Right}) gave {SignedLess}.");

            if (SignedGreater != (Signed(LeftNumber) > Signed(RightNumber)))
                Assert.Fail($"SignedGreaterThan({Left}, {Right}) gave {SignedGreater}.");
        }
    }

    [Fact(DisplayName = "Bytes, Decimal Text And Hexadecimal Text Round-Trip On Random Operands.")]
    public void DifferentialRoundTrips()
    {
        // Arrange
        var Random = new Random(Seed);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Value, Number) = NextOperand(Random);

            // Act
            var FromBytes = new UInt256(Value.ToBytes());

            var Decimal = Value.ToString("D", CultureInfo.InvariantCulture);

            var FromDecimal = UInt256.Parse(Decimal, CultureInfo.InvariantCulture);

            var FromHexadecimal = UInt256.Parse(Value.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            // Assert
            if (FromBytes != Value || FromDecimal != Value || FromHexadecimal != Value)
                Assert.Fail($"{Value} did not round-trip.");

            if (Decimal != Number.ToString(CultureInfo.InvariantCulture))
                Assert.Fail($"{Value} formatted as {Decimal}.");
        }
    }

    private static void Differential(string Operation, Func<UInt256, UInt256, UInt256> Actual, Func<BigInteger, BigInteger, BigInteger> Expected)
    {
        var Random = new Random(Seed);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Left, LeftNumber) = NextOperand(Random);

            var (Right, RightNumber) = NextOperand(Random);

            var Result = Actual(Left, Right);

            var Wanted = Expected(LeftNumber, RightNumber);

            if (Result.ToBigInteger() != Wanted)
                Assert.Fail($"{Operation}({Left}, {Right}) gave {Result}, expected 0x{Wanted:x}.");
        }
    }

    /// <summary>
    /// Draws one operand, both as the type under test and as the <see cref="BigInteger"/> the
    /// oracle works on. Both are built from the same 32 bytes, independently of each other.
    /// </summary>
    private static (UInt256 Word, BigInteger Number) NextOperand(Random Random)
    {
        var Bytes = new byte[32];

        var Kind = Random.Next(4);

        // 0: 32 random bytes. 1: a random number of low bytes. 2: boundary words. 3: an edge value.
        if (Kind is 0)
            Random.NextBytes(Bytes);

        if (Kind is 1)
            Random.NextBytes(Bytes.AsSpan(Random.Next(0, 33)));

        if (Kind is 2)
            FillBoundaryWords(Random, Bytes);

        if (Kind is 3)
        {
            var Edge = Number(EdgeValues[Random.Next(EdgeValues.Length)]).ToByteArray(isUnsigned: true, isBigEndian: true);

            Edge.CopyTo(Bytes, 32 - Edge.Length);
        }

        return (new UInt256(Bytes), new BigInteger(Bytes, isUnsigned: true, isBigEndian: true));
    }

    private static void FillBoundaryWords(Random Random, byte[] Bytes)
    {
        var Significant = Random.Next(1, 9);

        for (var Index = 0; Index < Significant; Index++)
        {
            var Chunk = Random.Next(4) is 0
                ? (uint)Random.NextInt64(0, 1L << 32)
                : BoundaryWords[Random.Next(BoundaryWords.Length)];

            BinaryPrimitives.WriteUInt32BigEndian(Bytes.AsSpan(28 - (Index * 4)), Chunk);
        }
    }
}
