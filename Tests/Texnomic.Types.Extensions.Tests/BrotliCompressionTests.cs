using System.Text;

namespace Texnomic.Types.Extensions.Tests;

public class BrotliCompressionTests
{
    public static TheoryData<string, string> Payloads => new()
    {
        { "empty", "" },
        { "single char", "x" },
        { "short ascii", "Hello, World!" },
        {
            "lorem ipsum",
            "Lorem ipsum dolor sit amet, consectetur adipiscing elit. " +
            "Sed do eiusmod tempor incididunt ut labore et dolore magna aliqua. " +
            "Ut enim ad minim veniam, quis nostrud exercitation ullamco laboris nisi ut aliquip ex ea commodo consequat."
        },
        { "highly compressible", new string('a', 4096) },
        { "patterned", string.Concat(Enumerable.Repeat("abcdefghij", 512)) },
        {
            "json document",
            """{"id":42,"name":"Texnomic.Types.Extensions","tags":["dotnet","extensions","brotli","biginteger"],"nested":{"value":3.14159265358979,"flag":true,"items":[1,2,3,4,5,6,7,8,9,10]}}"""
        },
        { "unicode greek", "Τὰ πάντα ῥεῖ καὶ οὐδὲν μένει — Ἡράκλειτος" },
        { "unicode japanese", "すべては流れ、何ひとつとどまらない。" },
        { "unicode emoji", "🌊🚀💻🎉 flow, fly, code, celebrate! — π ≈ 3.14159" },
        {
            "mixed lines",
            string.Join("\n", Enumerable.Range(0, 200).Select(I => $"line {I}: payload data {I * 7} — value=0x{I:x4}"))
        },
    };

    // ---------------------------------------------------------------------
    // Sync round-trip: Compress + Decompress preserves the original bytes/text.
    // ---------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Payloads))]
    public void Sync_RoundTrip_PreservesText(string Label, string Original)
    {
        _ = Label;

        var Bytes = Encoding.UTF8.GetBytes(Original);
        var Compressed = Bytes.Compress();
        var Decompressed = Compressed.Decompress();

        Assert.Equal(Bytes, Decompressed);
        Assert.Equal(Original, Encoding.UTF8.GetString(Decompressed));
    }

    // ---------------------------------------------------------------------
    // Async round-trip: CompressAsync + DecompressAsync preserves the original bytes/text.
    // ---------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Payloads))]
    public async Task Async_RoundTrip_PreservesText(string Label, string Original)
    {
        _ = Label;

        var Bytes = Encoding.UTF8.GetBytes(Original);
        var Compressed = await Bytes.CompressAsync();
        var Decompressed = await Compressed.DecompressAsync();

        Assert.Equal(Bytes, Decompressed);
        Assert.Equal(Original, Encoding.UTF8.GetString(Decompressed));
    }

    // ---------------------------------------------------------------------
    // Sync round-trip via ReadOnlySpan<byte>: Compress + Decompress preserves
    // the original. Exercises the ReadOnlySpan<byte> extension surface.
    // ---------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Payloads))]
    public void Sync_ReadOnlySpan_RoundTrip_PreservesText(string Label, string Original)
    {
        _ = Label;

        var Bytes = Encoding.UTF8.GetBytes(Original);
        ReadOnlySpan<byte> Source = Bytes;

        var Compressed = Source.Compress();
        var Decompressed = ((ReadOnlySpan<byte>)Compressed).Decompress();

        Assert.Equal(Bytes, Decompressed);
        Assert.Equal(Original, Encoding.UTF8.GetString(Decompressed));
    }

    // ---------------------------------------------------------------------
    // Sync round-trip via Span<byte>: Compress + Decompress preserves the
    // original. Exercises the writable Span<byte> extension surface.
    // ---------------------------------------------------------------------

    [Theory]
    [MemberData(nameof(Payloads))]
    public void Sync_Span_RoundTrip_PreservesText(string Label, string Original)
    {
        _ = Label;

        var Bytes = Encoding.UTF8.GetBytes(Original);
        Span<byte> Source = Bytes;

        var Compressed = Source.Compress();
        var Decompressed = ((Span<byte>)Compressed).Decompress();

        Assert.Equal(Bytes, Decompressed);
        Assert.Equal(Original, Encoding.UTF8.GetString(Decompressed));
    }

    // ---------------------------------------------------------------------
    // Compression ratio sanity — compressible payloads should shrink (sync).
    // ---------------------------------------------------------------------

    [Fact]
    public void Sync_HighlyCompressible_ShrinksToFractionOfOriginal()
    {
        var Bytes = Encoding.UTF8.GetBytes(new string('a', 4096));
        var Compressed = Bytes.Compress();

        Assert.True(
            Compressed.Length < Bytes.Length / 4,
            $"Expected compressed payload to be < 25% of original ({Bytes.Length} bytes); got {Compressed.Length}.");
    }

    // ---------------------------------------------------------------------
    // Compression ratio sanity — compressible payloads should shrink (async).
    // ---------------------------------------------------------------------

    [Fact]
    public async Task Async_HighlyCompressible_ShrinksToFractionOfOriginal()
    {
        var Bytes = Encoding.UTF8.GetBytes(new string('a', 4096));
        var Compressed = await Bytes.CompressAsync();

        Assert.True(
            Compressed.Length < Bytes.Length / 4,
            $"Expected compressed payload to be < 25% of original ({Bytes.Length} bytes); got {Compressed.Length}.");
    }
}
