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
            var Left = UInt256.ShiftLeft(Shift.ToInt32Saturating(), Value);

            var Right = UInt256.ShiftRight(Shift.ToInt32Saturating(), Value);

            var Arithmetic = UInt256.ShiftRightArithmetic(Shift.ToInt32Saturating(), Value);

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
            var Actual = UInt256.SignExtend(ByteIndex.ToInt32Saturating(), Value);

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

    [Fact(DisplayName = "Divide And Mod Match BigInteger For Every Combination Of Boundary Limbs.")]
    public void LimbMatrixDivide()
    {
        // Arrange: all 256 values whose four limbs are each 0, 1, 2^63 or 2^64 - 1. Every
        // dividend width meets every divisor width, with limbs on the carry and estimate
        // boundaries of long division: 65,280 pairs.
        var Values = BoundaryLimbValues();

        foreach (var (Left, LeftNumber) in Values)
        {
            foreach (var (Right, RightNumber) in Values)
            {
                if (RightNumber.IsZero)
                    continue;

                // Act
                var Quotient = UInt256.Divide(Left, Right);

                var Remainder = UInt256.Mod(Left, Right);

                // Assert
                if (Quotient.ToBigInteger() != LeftNumber / RightNumber || Remainder.ToBigInteger() != LeftNumber % RightNumber)
                    Assert.Fail($"{Left} divided by {Right} gave {Quotient} remainder {Remainder}.");
            }
        }
    }

    [Fact(DisplayName = "Add, Subtract, Multiply And Compare Match BigInteger For Every Combination Of Boundary Limbs.")]
    public void LimbMatrixArithmetic()
    {
        // Arrange: the same 256 boundary-limb values, so every carry and borrow chain between
        // limbs is exercised in both directions: 65,536 pairs.
        var Values = BoundaryLimbValues();

        foreach (var (Left, LeftNumber) in Values)
        {
            foreach (var (Right, RightNumber) in Values)
            {
                // Act
                var Sum = UInt256.Add(Left, Right);

                var Difference = UInt256.Subtract(Left, Right);

                var Product = UInt256.Multiply(Left, Right);

                var Order = Math.Sign(Left.CompareTo(Right));

                // Assert
                if (Sum.ToBigInteger() != Wrap(LeftNumber + RightNumber))
                    Assert.Fail($"Add({Left}, {Right}) gave {Sum}.");

                if (Difference.ToBigInteger() != Wrap(LeftNumber - RightNumber))
                    Assert.Fail($"Subtract({Left}, {Right}) gave {Difference}.");

                if (Product.ToBigInteger() != Wrap(LeftNumber * RightNumber))
                    Assert.Fail($"Multiply({Left}, {Right}) gave {Product}.");

                if (Order != LeftNumber.CompareTo(RightNumber))
                    Assert.Fail($"CompareTo({Left}, {Right}) gave {Order}.");
            }
        }
    }

    [Fact(DisplayName = "AddMod And MulMod Match BigInteger Across Boundary Limbs.")]
    public void LimbMatrixModular()
    {
        // Arrange: every boundary-limb value as the left operand and as the modulus, against
        // four right operands that keep the sum and product wide: 260,100 triples.
        var Values = BoundaryLimbValues();

        UInt256[] Rights =
        [
            UInt256.MaxValue,
            Word(SignBit),
            new UInt256(ulong.MaxValue, 1, 1UL << 63, ulong.MaxValue),
            new UInt256(1, ulong.MaxValue, ulong.MaxValue, 1UL << 63),
        ];

        foreach (var (Left, LeftNumber) in Values)
        {
            foreach (var Right in Rights)
            {
                var RightNumber = Right.ToBigInteger();

                foreach (var (Modulo, ModuloNumber) in Values)
                {
                    if (ModuloNumber.IsZero)
                        continue;

                    // Act
                    var Sum = UInt256.AddMod(Left, Right, Modulo);

                    var Product = UInt256.MulMod(Left, Right, Modulo);

                    // Assert
                    if (Sum.ToBigInteger() != (LeftNumber + RightNumber) % ModuloNumber)
                        Assert.Fail($"AddMod({Left}, {Right}, {Modulo}) gave {Sum}.");

                    if (Product.ToBigInteger() != LeftNumber * RightNumber % ModuloNumber)
                        Assert.Fail($"MulMod({Left}, {Right}, {Modulo}) gave {Product}.");
                }
            }
        }
    }

    [Fact(DisplayName = "MulDiv And MulDivRoundingUp Match BigInteger On Random Operands.")]
    public void DifferentialMulDiv()
    {
        // Arrange
        var Random = new Random(Seed + 40);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Left, _) = NextOperand(Random);

            var (Right, _) = NextOperand(Random);

            var (Denominator, _) = NextOperand(Random);

            // Act and assert
            AssertMulDiv(Left, Right, Denominator);
        }
    }

    [Fact(DisplayName = "MulDiv Matches BigInteger When The Quotient Just Fits.")]
    public void DifferentialMulDivNearLimit()
    {
        // Arrange: random operands almost always overflow or stay small, so the denominator is
        // taken from the operands themselves: Left * Right / Left is Right, and one either side
        // of Left puts the quotient on both sides of the 256-bit limit.
        var Random = new Random(Seed + 41);

        for (var Iteration = 0; Iteration < Iterations; Iteration++)
        {
            var (Left, LeftNumber) = NextOperand(Random);

            var (Right, _) = NextOperand(Random);

            if (LeftNumber < 2 || LeftNumber == Modulus - 1)
                continue;

            // Act and assert
            AssertMulDiv(Left, Right, Left);

            AssertMulDiv(Left, Right, Word(LeftNumber - 1));

            AssertMulDiv(Left, Right, Word(LeftNumber + 1));
        }
    }

    [Fact(DisplayName = "MulDiv Matches BigInteger Across Boundary Limbs.")]
    public void LimbMatrixMulDiv()
    {
        // Arrange: every boundary-limb value as the left operand and as the denominator, against
        // two right operands, one small and one wide: 130,560 triples.
        var Values = BoundaryLimbValues();

        UInt256[] Rights =
        [
            new UInt256(ulong.MaxValue, 1, 0, 0),
            new UInt256(1, ulong.MaxValue, ulong.MaxValue, 1UL << 63),
        ];

        foreach (var (Left, _) in Values)
        {
            foreach (var Right in Rights)
            {
                foreach (var (Denominator, _) in Values)
                {
                    // Act and assert
                    AssertMulDiv(Left, Right, Denominator);
                }
            }
        }
    }

    /// <summary>All 256 values whose four limbs are each 0, 1, 2^63 or 2^64 - 1, with their oracle form.</summary>
    private static List<(UInt256 Word, BigInteger Number)> BoundaryLimbValues()
    {
        ulong[] Limbs = [0, 1, 1UL << 63, ulong.MaxValue];

        var Values = new List<(UInt256 Word, BigInteger Number)>();

        for (var Pattern = 0; Pattern < 256; Pattern++)
        {
            var Limb0 = Limbs[Pattern & 3];

            var Limb1 = Limbs[(Pattern >> 2) & 3];

            var Limb2 = Limbs[(Pattern >> 4) & 3];

            var Limb3 = Limbs[(Pattern >> 6) & 3];

            var Number = (new BigInteger(Limb3) << 192) + (new BigInteger(Limb2) << 128) + (new BigInteger(Limb1) << 64) + Limb0;

            Values.Add((new UInt256(Limb0, Limb1, Limb2, Limb3), Number));
        }

        return Values;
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
