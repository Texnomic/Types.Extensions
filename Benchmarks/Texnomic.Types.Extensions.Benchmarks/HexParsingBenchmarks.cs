using BenchmarkDotNet.Attributes;

namespace Texnomic.Types.Extensions.Benchmarks;

[MemoryDiagnoser]
public class HexParsingBenchmarks
{
    private string ShortHex = "0xdeadbeef";
    private string LongHex = "0x" + new string('a', 512);
    private string UInt256Hex = "0x" + new string('f', 64);

    [Benchmark]
    public byte[] HexToBytes_Short() => ShortHex.HexToBytes();

    [Benchmark]
    public byte[] HexToBytes_Long() => LongHex.HexToBytes();

    [Benchmark]
    public System.Numerics.BigInteger HexToUInt256_Max() => UInt256Hex.HexToUInt256();

    [Benchmark]
    public string ByteArray_AsHex_Short()
    {
        byte[] Bytes = [0xde, 0xad, 0xbe, 0xef];
        return Bytes.AsHex();
    }
}
