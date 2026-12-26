namespace Texnomic.Types.Extensions.Tests;

/// <summary>
/// Tests for <see cref="UInt256"/>. Expected values come either from the Ethereum Yellow Paper
/// rules written out by hand, or from <see cref="BigInteger"/> arithmetic reduced modulo 2^256,
/// never from <see cref="UInt256"/> itself.
/// </summary>
public sealed partial class UInt256Tests
{
    private static readonly BigInteger Modulus = BigInteger.One << 256;

    private static readonly BigInteger SignBit = BigInteger.One << 255;

    /// <summary>
    /// 0, 1, 2^64 - 1, 2^64, 2^64 + 1, 2^128 - 1, 2^128, 2^192, 2^255 - 1, 2^255, 2^256 - 1, as
    /// hexadecimal digits: every limb boundary from both sides, and the sign boundary.
    /// </summary>
    private static readonly string[] EdgeValues =
    [
        "0",
        "1",
        "ffffffffffffffff",
        "10000000000000000",
        "10000000000000001",
        new string('f', 32),
        $"1{new string('0', 32)}",
        $"1{new string('0', 48)}",
        $"7{new string('f', 63)}",
        $"8{new string('0', 63)}",
        new string('f', 64),
    ];

    private static readonly int[] ShiftCounts = [0, 1, 63, 64, 65, 127, 128, 191, 192, 255, 256, 257, 1000];

    public static TheoryData<string> Edges => [.. EdgeValues];

    public static TheoryData<string, string> EdgePairs
    {
        get
        {
            var Data = new TheoryData<string, string>();

            foreach (var Left in EdgeValues)
            {
                foreach (var Right in EdgeValues)
                    Data.Add(Left, Right);
            }

            return Data;
        }
    }

    /// <summary>Every pair of edge values whose second member is not zero.</summary>
    public static TheoryData<string, string> EdgePairsWithDivisor
    {
        get
        {
            var Data = new TheoryData<string, string>();

            foreach (var Left in EdgeValues)
            {
                foreach (var Right in EdgeValues[1..])
                    Data.Add(Left, Right);
            }

            return Data;
        }
    }

    public static TheoryData<string, string, string> EdgeTriples
    {
        get
        {
            var Data = new TheoryData<string, string, string>();

            foreach (var Left in EdgeValues)
            {
                foreach (var Right in EdgeValues)
                {
                    foreach (var Third in EdgeValues)
                        Data.Add(Left, Right, Third);
                }
            }

            return Data;
        }
    }

    public static TheoryData<string, int> EdgeShifts
    {
        get
        {
            var Data = new TheoryData<string, int>();

            foreach (var Value in EdgeValues)
            {
                foreach (var Shift in ShiftCounts)
                    Data.Add(Value, Shift);
            }

            return Data;
        }
    }

    public static TheoryData<string, int> EdgeByteIndexes
    {
        get
        {
            var Data = new TheoryData<string, int>();

            foreach (var Value in EdgeValues)
            {
                for (var Index = 0; Index <= 33; Index++)
                    Data.Add(Value, Index);
            }

            return Data;
        }
    }

    /// <summary>Reads unsigned hexadecimal digits through <see cref="BigInteger"/>, not through the type under test.</summary>
    private static BigInteger Number(string Hex) => BigInteger.Parse($"0{Hex}", NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    private static UInt256 Word(string Hex) => UInt256.FromBigInteger(Number(Hex));

    private static UInt256 Word(BigInteger Value) => UInt256.FromBigInteger(Value);

    /// <summary>Reduces any integer into the range 0 to 2^256 - 1.</summary>
    private static BigInteger Wrap(BigInteger Value) => ((Value % Modulus) + Modulus) % Modulus;

    /// <summary>Reads a 256-bit word as a two's complement signed integer.</summary>
    private static BigInteger Signed(BigInteger Value)
        => Value >= SignBit
            ? Value - Modulus
            : Value;

    /// <summary>The two's complement encoding of a small negative number.</summary>
    private static UInt256 Negative(long Magnitude) => Word(Modulus - Magnitude);
}
