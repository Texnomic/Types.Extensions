using BenchmarkDotNet.Attributes;

namespace Texnomic.Types.Extensions.Benchmarks;

[MemoryDiagnoser]
public class BoyerMooreBenchmarks
{
    private byte[] Haystack = null!;
    private byte[] Needle = null!;

    [GlobalSetup]
    public void Setup()
    {
        Haystack = new byte[1024 * 1024];
        var Random = new Random(42);
        Random.NextBytes(Haystack);
        Needle = [0xde, 0xad, 0xbe, 0xef, 0xfe, 0xed];
        // Plant the needle near the end to exercise the full scan.
        Needle.CopyTo(Haystack.AsSpan(Haystack.Length - Needle.Length));
    }

    [Benchmark(Baseline = true)]
    public int IndexOf_SpanBuiltin() => ((ReadOnlySpan<byte>)Haystack).IndexOf((ReadOnlySpan<byte>)Needle);

    [Benchmark]
    public int BoyerMoore_FirstMatch() => ((ReadOnlySpan<byte>)Haystack).BoyerMooreIndexOf(Needle);

    [Benchmark]
    public int BoyerMoore_AllMatches() => ((ReadOnlySpan<byte>)Haystack).BoyerMooreSearch(Needle).Count;
}
