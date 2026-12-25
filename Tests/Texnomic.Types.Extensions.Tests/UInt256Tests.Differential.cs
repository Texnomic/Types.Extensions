namespace Texnomic.Types.Extensions.Tests;

/// <summary>
/// Randomised differential tests: every operation is run on thousands of operand sets from a
/// fixed seed and compared with <see cref="BigInteger"/> arithmetic reduced modulo 2^256.
/// </summary>
public sealed partial class UInt256Tests
{
    /// <summary>The base seed. Each operation adds its own offset, so no two share operands.</summary>
    private const int Seed = 20261225;

    private const int Iterations = 5000;

    /// <summary>
    /// 32-bit words that sit on the carry, borrow and quotient-estimate boundaries of
    /// multi-word arithmetic. Purely random words almost never reach them.
    /// </summary>
    private static readonly uint[] BoundaryWords = [0, 1, 2, 0x7FFFFFFF, 0x80000000, 0x80000001, 0xFFFFFFFE, 0xFFFFFFFF];

    [Fact(DisplayName = "Add Matches BigInteger On Random Operands.")]
    public void DifferentialAdd()
        => Differential("Add", Seed + 1, UInt256.Add, (Left, Right) => Wrap(Left + Right));

    [Fact(DisplayName = "Subtract Matches BigInteger On Random Operands.")]
    public void DifferentialSubtract()
        => Differential("Subtract", Seed + 2, UInt256.Subtract, (Left, Right) => Wrap(Left - Right));

    [Fact(DisplayName = "Multiply Matches BigInteger On Random Operands.")]
    public void DifferentialMultiply()
        => Differential("Multiply", Seed + 3, UInt256.Multiply, (Left, Right) => Wrap(Left * Right));

    [Fact(DisplayName = "Divide Matches BigInteger On Random Operands.")]
    public void DifferentialDivide()
        => Differential("Divide", Seed + 4, UInt256.Divide, (Left, Right) => Right.IsZero ? BigInteger.Zero : Left / Right);

    [Fact(DisplayName = "Mod Matches BigInteger On Random Operands.")]
    public void DifferentialMod()
        => Differential("Mod", Seed + 5, UInt256.Mod, (Left, Right) => Right.IsZero ? BigInteger.Zero : Left % Right);

    [Fact(DisplayName = "SignedDivide Matches BigInteger On Random Operands.")]
    public void DifferentialSignedDivide()
        => Differential(
            "SignedDivide",
            Seed + 6,
            UInt256.SignedDivide,
            (Left, Right) => Right.IsZero ? BigInteger.Zero : Wrap(BigInteger.Divide(Signed(Left), Signed(Right))));

    [Fact(DisplayName = "SignedMod Matches BigInteger On Random Operands.")]
    public void DifferentialSignedMod()
        => Differential(
            "SignedMod",
            Seed + 7,
            UInt256.SignedMod,
            (Left, Right) => Right.IsZero ? BigInteger.Zero : Wrap(BigInteger.Remainder(Signed(Left), Signed(Right))));

    [Fact(DisplayName = "Exp Matches BigInteger On Random Operands.")]
    public void DifferentialExp()
        => Differential("Exp", Seed + 8, UInt256.Exp, (Left, Right) => BigInteger.ModPow(Left, Right, Modulus));

    [Fact(DisplayName = "And, Or And Xor Match BigInteger On Random Operands.")]
    public void DifferentialBitwise()
    {
        Differential("And", Seed + 9, UInt256.And, (Left, Right) => Left & Right);

        Differential("Or", Seed + 10, UInt256.Or, (Left, Right) => Left | Right);

        Differential("Xor", Seed + 11, UInt256.Xor, (Left, Right) => Left ^ Right);

        Differential("Not", Seed + 12, (Left, _) => UInt256.Not(Left), (Left, _) => Modulus - 1 - Left);
    }

    [Fact(DisplayName = "AddMod Matches BigInteger On Random Operands.")]
    public void DifferentialAddMod()
    {
        // Arrange
        var Random = new Random(Seed + 21);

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
        var Random = new Random(Seed + 22);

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
        var Random = new Random(Seed + 23);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Value, Number) = NextOperand(Random);

            // Most counts are small; one in eight is a whole random word, almost always 256 or more.
            var (Shift, Count) = Random.Next(8) is 0
                ? NextOperand(Random)
                : NextCount(Random);

            var Saturated = Count >= 256;

            var Bits = Saturated ? 0 : (int)Count;

            var ExpectedLeft = Saturated ? BigInteger.Zero : Wrap(Number << Bits);

            var ExpectedRight = Saturated ? BigInteger.Zero : Number >> Bits;

            var ExpectedArithmetic = Saturated
                ? (Signed(Number).Sign < 0 ? Modulus - 1 : BigInteger.Zero)
                : Wrap(Signed(Number) >> Bits);

            // Act
            var Left = UInt256.ShiftLeft(Shift, Value);

            var Right = UInt256.ShiftRight(Shift, Value);

            var Arithmetic = UInt256.ShiftRightArithmetic(Shift, Value);

            // Assert
            if (Left.ToBigInteger() != ExpectedLeft)
                Assert.Fail($"ShiftLeft({Shift}, {Value}) gave {Left}.");

            if (Right.ToBigInteger() != ExpectedRight)
                Assert.Fail($"ShiftRight({Shift}, {Value}) gave {Right}.");

            if (Arithmetic.ToBigInteger() != ExpectedArithmetic)
                Assert.Fail($"ShiftRightArithmetic({Shift}, {Value}) gave {Arithmetic}.");
        }
    }

    [Fact(DisplayName = "SignExtend Matches The Yellow Paper Definition On Random Operands.")]
    public void DifferentialSignExtend()
    {
        // Arrange
        var Random = new Random(Seed + 24);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Value, Number) = NextOperand(Random);

            // Most indexes are small; one in eight is a whole random word, almost always above 31.
            var (ByteIndex, IndexNumber) = Random.Next(8) is 0
                ? NextOperand(Random)
                : NextIndex(Random);

            var Expected = IndexNumber >= 31
                ? Number
                : ExtendSign(Number, (int)IndexNumber);

            // Act
            var Actual = UInt256.SignExtend(ByteIndex, Value);

            // Assert
            if (Actual.ToBigInteger() != Expected)
                Assert.Fail($"SignExtend({ByteIndex}, {Value}) gave {Actual}.");
        }
    }

    [Fact(DisplayName = "Comparisons Match BigInteger On Random Operands.")]
    public void DifferentialComparison()
    {
        // Arrange
        var Random = new Random(Seed + 25);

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
        var Random = new Random(Seed + 26);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Value, Number) = NextOperand(Random);

            // Act
            var FromBytes = new UInt256(Value.ToBytes());

            var Decimal = Value.ToString("D", CultureInfo.InvariantCulture);

            var FromDecimal = UInt256.Parse(Decimal, CultureInfo.InvariantCulture);

            var FromHexadecimal = UInt256.Parse(Value.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

            var FromDefault = UInt256.Parse(Value.ToString(), CultureInfo.InvariantCulture);

            // Assert
            if (FromBytes != Value || FromDecimal != Value || FromHexadecimal != Value || FromDefault != Value)
                Assert.Fail($"{Value} did not round-trip.");

            if (Decimal != Number.ToString(CultureInfo.InvariantCulture))
                Assert.Fail($"{Value} formatted as {Decimal}.");
        }
    }

    private static void Differential(string Operation, int OperationSeed, Func<UInt256, UInt256, UInt256> Actual, Func<BigInteger, BigInteger, BigInteger> Expected)
    {
        var Random = new Random(OperationSeed);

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

        var Kind = Random.Next(7);

        // 0: 32 random bytes. 1: a random number of low bytes. 2: boundary 32-bit words.
        // 3: an edge value. 4: limbs of all zeros or all ones. 5: a small value.
        // 6: a power of two, or one either side of it.
        if (Kind is 0)
            Random.NextBytes(Bytes);

        if (Kind is 1)
            Random.NextBytes(Bytes.AsSpan(Random.Next(0, 33)));

        if (Kind is 2)
            FillBoundaryWords(Random, Bytes);

        if (Kind is 3)
            WriteRightAligned(Number(EdgeValues[Random.Next(EdgeValues.Length)]), Bytes);

        if (Kind is 4)
            FillSolidLimbs(Random, Bytes);

        if (Kind is 5)
            WriteRightAligned(Random.Next(0, 1 << 16), Bytes);

        if (Kind is 6)
            WriteRightAligned(Wrap((BigInteger.One << Random.Next(0, 256)) + Random.Next(-1, 2)), Bytes);

        return (new UInt256(Bytes), new BigInteger(Bytes, isUnsigned: true, isBigEndian: true));
    }

    private static (UInt256 Word, BigInteger Number) NextIndex(Random Random)
    {
        var Index = Random.Next(0, 40);

        return (new UInt256((ulong)Index), Index);
    }

    private static (UInt256 Word, BigInteger Number) NextCount(Random Random)
    {
        var Count = Random.Next(0, 300);

        return (new UInt256((ulong)Count), Count);
    }

    private static void WriteRightAligned(BigInteger Value, byte[] Bytes)
    {
        var Minimal = Value.ToByteArray(isUnsigned: true, isBigEndian: true);

        Minimal.CopyTo(Bytes, 32 - Minimal.Length);
    }

    private static void FillSolidLimbs(Random Random, byte[] Bytes)
    {
        for (var Limb = 0; Limb < 4; Limb++)
        {
            if (Random.Next(2) is 1)
                Bytes.AsSpan(Limb * 8, 8).Fill(0xff);
        }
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
