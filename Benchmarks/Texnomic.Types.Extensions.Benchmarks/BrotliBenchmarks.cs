using BenchmarkDotNet.Attributes;

namespace Texnomic.Types.Extensions.Benchmarks;

[MemoryDiagnoser]
public class BrotliBenchmarks
{
    private byte[] Payload = null!;
    private byte[] Compressed = null!;

    [Params(1024, 65536, 524288)]
    public int Size;

    [GlobalSetup]
    public void Setup()
    {
        Payload = new byte[Size];
        var Random = new Random(42);
        Random.NextBytes(Payload);
        Compressed = Payload.Compress();
    }

    [Benchmark]
    public byte[] Compress() => Payload.Compress();

    [Benchmark]
    public byte[] Decompress() => Compressed.Decompress();
}
