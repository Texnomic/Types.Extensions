namespace Texnomic.Types.Extensions.Benchmarks;

/// <summary>
/// <see cref="Int256"/> against <see cref="BigInteger"/> doing the same signed operation, where
/// the <see cref="BigInteger"/> result is reduced back into the signed 256-bit range. Each
/// category reports the ratio to its <see cref="BigInteger"/> baseline.
/// </summary>
/// <remarks>
/// The class is unsealed because BenchmarkDotNet derives from benchmark classes.
/// </remarks>
[MemoryDiagnoser]
[GroupBenchmarksBy(BenchmarkLogicalGroupRule.ByCategory)]
[CategoriesColumn]
public class Int256Benchmarks
{
    private static readonly BigInteger Modulus = BigInteger.One << 256;

    private static readonly BigInteger Largest = (BigInteger.One << 255) - 1;

    private Int256 Left;

    private Int256 Right;

    private Int256 Divisor;

    private BigInteger LeftNumber;

    private BigInteger RightNumber;

    private BigInteger DivisorNumber;

    [GlobalSetup]
    public void Setup()
    {
        var Random = new Random(42);

        var LeftBytes = new byte[32];

        var RightBytes = new byte[32];

        var DivisorBytes = new byte[20];

        Random.NextBytes(LeftBytes);

        Random.NextBytes(RightBytes);

        Random.NextBytes(DivisorBytes);

        // A negative 256-bit left operand, a positive 255-bit right one and a positive 159-bit
        // divisor, so the signed paths run: the magnitudes are taken and the sign is put back.
        LeftBytes[0] |= 0x80;

        RightBytes[0] = (byte)((RightBytes[0] & 0x7f) | 0x40);

        DivisorBytes[0] = (byte)((DivisorBytes[0] & 0x7f) | 0x40);

        Left = new Int256(LeftBytes);

        Right = new Int256(RightBytes);

        Divisor = new Int256(DivisorBytes);

        LeftNumber = new BigInteger(LeftBytes, isUnsigned: false, isBigEndian: true);

        RightNumber = new BigInteger(RightBytes, isUnsigned: false, isBigEndian: true);

        DivisorNumber = new BigInteger(DivisorBytes, isUnsigned: false, isBigEndian: true);
    }

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Add")]
    public BigInteger AddBigInteger() => Reduce(LeftNumber + RightNumber);

    [Benchmark]
    [BenchmarkCategory("Add")]
    public Int256 Add() => Int256.Add(Left, Right);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Multiply")]
    public BigInteger MultiplyBigInteger() => Reduce(LeftNumber * RightNumber);

    [Benchmark]
    [BenchmarkCategory("Multiply")]
    public Int256 Multiply() => Int256.Multiply(Left, Right);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Divide")]
    public BigInteger DivideBigInteger() => BigInteger.Divide(LeftNumber, DivisorNumber);

    [Benchmark]
    [BenchmarkCategory("Divide")]
    public Int256 Divide() => Int256.Divide(Left, Divisor);

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Compare")]
    public bool CompareBigInteger() => LeftNumber < RightNumber;

    [Benchmark]
    [BenchmarkCategory("Compare")]
    public bool Compare() => Left < Right;

    /// <summary>Wraps into the range -2^255 to 2^255 - 1, as the fixed-width type does for free.</summary>
    private static BigInteger Reduce(BigInteger Value)
    {
        var Unsigned = ((Value % Modulus) + Modulus) % Modulus;

        return Unsigned > Largest
            ? Unsigned - Modulus
            : Unsigned;
    }
}
