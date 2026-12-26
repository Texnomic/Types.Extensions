namespace Texnomic.Types.Extensions.Tests;

/// <summary>
/// Tests for <see cref="Int256"/>. Expected values come from <see cref="BigInteger"/> arithmetic
/// reduced into the signed 256-bit range, or from rules written out by hand, never from
/// <see cref="Int256"/> itself. Operands are built from bytes and results are read back from
/// bytes, so the conversions under test are not part of the oracle.
/// </summary>
public sealed partial class Int256Tests
{
    private const int Iterations = 5000;

    private static readonly BigInteger Modulus = BigInteger.One << 256;

    private static readonly BigInteger Min = -(BigInteger.One << 255);

    private static readonly BigInteger Max = (BigInteger.One << 255) - 1;

    /// <summary>
    /// 0, 1, -1, the smallest and largest values and their neighbours, and plus and minus every
    /// limb boundary: 2^63, 2^64, 2^127, 2^128, 2^191, 2^192, each also one below.
    /// </summary>
    private static readonly BigInteger[] Edges = BuildEdges();

    private static readonly int[] ShiftCounts = [0, 1, 63, 64, 65, 127, 128, 191, 192, 254, 255, 256, 257, 511, 1000, int.MaxValue];

    private static BigInteger[] BuildEdges()
    {
        List<BigInteger> Values = [0, 1, -1, 2, -2, Min, Min + 1, Max, Max - 1];

        foreach (var Power in (int[])[63, 64, 127, 128, 191, 192])
        {
            var Boundary = BigInteger.One << Power;

            Values.AddRange([Boundary, -Boundary, Boundary - 1, -(Boundary - 1), Boundary + 1, -(Boundary + 1)]);
        }

        return [.. Values];
    }

    /// <summary>Reduces any integer into the range -2^255 to 2^255 - 1, as 256-bit two's complement wraps.</summary>
    private static BigInteger Reduce(BigInteger Value)
    {
        var Unsigned = ((Value % Modulus) + Modulus) % Modulus;

        return Unsigned > Max
            ? Unsigned - Modulus
            : Unsigned;
    }

    private static bool Fits(BigInteger Value) => Value >= Min && Value <= Max;

    /// <summary>Builds a value from the 32 bytes of its two's complement encoding, written by <see cref="BigInteger"/>.</summary>
    private static Int256 Make(BigInteger Value)
    {
        var Unsigned = ((Value % Modulus) + Modulus) % Modulus;

        var Bytes = new byte[32];

        var Minimal = Unsigned.ToByteArray(isUnsigned: true, isBigEndian: true);

        Minimal.CopyTo(Bytes, 32 - Minimal.Length);

        return new Int256(Bytes);
    }

    /// <summary>Reads a value back through its 32 bytes, which <see cref="BigInteger"/> decodes as two's complement.</summary>
    private static BigInteger Read(Int256 Value) => new(Value.ToBytes(), isUnsigned: false, isBigEndian: true);

    /// <summary>
    /// A random operand in a varied shape: any byte length up to 32 with either sign, a value
    /// near a power of two, or an edge value.
    /// </summary>
    private static BigInteger NextOperand(Random Random)
    {
        switch (Random.Next(8))
        {
            case 0:
                return Edges[Random.Next(Edges.Length)];

            case 1:
                return Reduce((BigInteger.One << Random.Next(256)) + Random.Next(-2, 3));

            case 2:
                return Random.Next(-1000, 1001);

            default:
                var Bytes = new byte[Random.Next(1, 33)];

                Random.NextBytes(Bytes);

                return new BigInteger(Bytes, isUnsigned: false, isBigEndian: true);
        }
    }

    private static void AssertEqual(BigInteger Expected, Int256 Actual, string What)
    {
        var Number = Read(Actual);

        if (Number != Expected)
            Assert.Fail($"{What}: expected {Expected}, got {Number}.");
    }

    private static void AssertThrows<TException>(Func<Int256> Operation, string What)
        where TException : Exception
    {
        try
        {
            var Result = Operation();

            Assert.Fail($"{What}: expected {typeof(TException).Name}, got {Read(Result)}.");
        }
        catch (TException)
        {
        }
    }
}
