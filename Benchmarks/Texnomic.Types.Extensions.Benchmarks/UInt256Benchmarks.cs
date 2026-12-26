namespace Texnomic.Types.Extensions.Benchmarks;

/// <summary>
/// <see cref="UInt256"/> against <see cref="BigInteger"/> doing the same EVM operation, where
/// the <see cref="BigInteger"/> result is reduced back into 256 bits. Each category reports the
/// ratio to its <see cref="BigInteger"/> baseline.
/// </summary>
/// <remarks>
/// The class is unsealed because BenchmarkDotNet derives from benchmark classes.
/// </remarks>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class UInt256Benchmarks
{
    private const int ShiftCount = 100;

    private static readonly BigInteger Mask = (BigInteger.One << 256) - 1;

    private static readonly BigInteger Modulus = BigInteger.One << 256;

    private byte[] LeftBytes;

    private byte[] Destination;

    private UInt256 Left;

    private UInt256 Right;

    private UInt256 Divisor;

    private UInt256 Prime;

    private UInt256 WideDivisor;

    private BigInteger LeftNumber;

    private BigInteger RightNumber;

    private BigInteger DivisorNumber;

    private BigInteger PrimeNumber;

    private BigInteger WideDivisorNumber;

    [GlobalSetup]
    public void Setup()
    {
        var Random = new Random(42);

        LeftBytes = new byte[32];

        var RightBytes = new byte[32];

        var DivisorBytes = new byte[20];

        Random.NextBytes(LeftBytes);

        Random.NextBytes(RightBytes);

        Random.NextBytes(DivisorBytes);

        // Top bits set, so every operand has its full width: 256, 256 and 160 bits.
        LeftBytes[0] |= 0x80;

        RightBytes[0] |= 0x80;

        DivisorBytes[0] |= 0x80;

        // The secp256k1 field prime, the modulus of most on-chain MULMOD calls.
        var PrimeBytes = Convert.FromHexString("fffffffffffffffffffffffffffffffffffffffffffffffffffffffefffffc2f");

        // A 224-bit divisor: four limbs, so division takes the widest path.
        var WideDivisorBytes = new byte[28];

        Random.NextBytes(WideDivisorBytes);

        WideDivisorBytes[0] |= 0x80;

        WideDivisor = new UInt256(WideDivisorBytes);

        WideDivisorNumber = new BigInteger(WideDivisorBytes, isUnsigned: true, isBigEndian: true);

        Destination = new byte[32];

        Left = new UInt256(LeftBytes);

        Right = new UInt256(RightBytes);

        Divisor = new UInt256(DivisorBytes);

        Prime = new UInt256(PrimeBytes);

        LeftNumber = new BigInteger(LeftBytes, isUnsigned: true, isBigEndian: true);

        RightNumber = new BigInteger(RightBytes, isUnsigned: true, isBigEndian: true);

        DivisorNumber = new BigInteger(DivisorBytes, isUnsigned: true, isBigEndian: true);

        PrimeNumber = new BigInteger(PrimeBytes, isUnsigned: true, isBigEndian: true);
    }

    [Benchmark(Baseline = true), BenchmarkCategory("Add")]
    public BigInteger BigIntegerAdd() => (LeftNumber + RightNumber) & Mask;

    [Benchmark, BenchmarkCategory("Add")]
    public UInt256 UInt256Add() => Left + Right;

    [Benchmark(Baseline = true), BenchmarkCategory("Multiply")]
    public BigInteger BigIntegerMultiply() => (LeftNumber * RightNumber) & Mask;

    [Benchmark, BenchmarkCategory("Multiply")]
    public UInt256 UInt256Multiply() => Left * Right;

    [Benchmark(Baseline = true), BenchmarkCategory("Divide")]
    public BigInteger BigIntegerDivide() => LeftNumber / DivisorNumber;

    [Benchmark, BenchmarkCategory("Divide")]
    public UInt256 UInt256Divide() => UInt256.Divide(Left, Divisor);

    [Benchmark(Baseline = true), BenchmarkCategory("Mod")]
    public BigInteger BigIntegerMod() => LeftNumber % DivisorNumber;

    [Benchmark, BenchmarkCategory("Mod")]
    public UInt256 UInt256Mod() => UInt256.Mod(Left, Divisor);

    [Benchmark(Baseline = true), BenchmarkCategory("DivideWide")]
    public BigInteger BigIntegerDivideWide() => LeftNumber / WideDivisorNumber;

    [Benchmark, BenchmarkCategory("DivideWide")]
    public UInt256 UInt256DivideWide() => UInt256.Divide(Left, WideDivisor);

    [Benchmark(Baseline = true), BenchmarkCategory("AddMod")]
    public BigInteger BigIntegerAddMod() => (LeftNumber + RightNumber) % PrimeNumber;

    [Benchmark, BenchmarkCategory("AddMod")]
    public UInt256 UInt256AddMod() => UInt256.AddMod(Left, Right, Prime);

    [Benchmark(Baseline = true), BenchmarkCategory("MulDiv")]
    public BigInteger BigIntegerMulDiv() => LeftNumber * DivisorNumber / WideDivisorNumber;

    [Benchmark, BenchmarkCategory("MulDiv")]
    public UInt256 UInt256MulDiv() => UInt256.MulDiv(Left, Divisor, WideDivisor);

    [Benchmark(Baseline = true), BenchmarkCategory("MulMod")]
    public BigInteger BigIntegerMulMod() => LeftNumber * RightNumber % PrimeNumber;

    [Benchmark, BenchmarkCategory("MulMod")]
    public UInt256 UInt256MulMod() => UInt256.MulMod(Left, Right, Prime);

    [Benchmark(Baseline = true), BenchmarkCategory("Exp")]
    public BigInteger BigIntegerExp() => BigInteger.ModPow(LeftNumber, RightNumber, Modulus);

    [Benchmark, BenchmarkCategory("Exp")]
    public UInt256 UInt256Exp() => UInt256.Exp(Left, Right);

    [Benchmark(Baseline = true), BenchmarkCategory("ShiftLeft")]
    public BigInteger BigIntegerShiftLeft() => (LeftNumber << ShiftCount) & Mask;

    [Benchmark, BenchmarkCategory("ShiftLeft")]
    public UInt256 UInt256ShiftLeft() => UInt256.ShiftLeft(ShiftCount, Left);

    [Benchmark(Baseline = true), BenchmarkCategory("ShiftRight")]
    public BigInteger BigIntegerShiftRight() => LeftNumber >> ShiftCount;

    [Benchmark, BenchmarkCategory("ShiftRight")]
    public UInt256 UInt256ShiftRight() => UInt256.ShiftRight(ShiftCount, Left);

    [Benchmark(Baseline = true), BenchmarkCategory("FromBytes")]
    public BigInteger BigIntegerFromBytes() => new(LeftBytes, isUnsigned: true, isBigEndian: true);

    [Benchmark, BenchmarkCategory("FromBytes")]
    public UInt256 UInt256FromBytes() => new(LeftBytes);

    [Benchmark(Baseline = true), BenchmarkCategory("ToBytes")]
    public bool BigIntegerToBytes() => LeftNumber.TryWriteBytes(Destination, out _, isUnsigned: true, isBigEndian: true);

    [Benchmark, BenchmarkCategory("ToBytes")]
    public bool UInt256ToBytes() => Left.TryWriteBytes(Destination, out _);
}
