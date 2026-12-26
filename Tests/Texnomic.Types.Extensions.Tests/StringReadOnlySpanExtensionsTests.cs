namespace Texnomic.Types.Extensions.Tests;

public sealed class StringReadOnlySpanExtensionsTests
{
    [Theory(DisplayName = "HexToUInt256 Parses A Prefixed Character Span Of Up To 64 Digits.")]
    [InlineData("0x", "0")]
    [InlineData("0x1", "1")]
    [InlineData("0xabc", "abc")]
    [InlineData("0xffffffffffffffff", "ffffffffffffffff")]
    [InlineData("0x10000000000000000", "10000000000000000")]
    [InlineData("0x5c504ed432cb51138bcf09aa5e8a410dd4a1e204ef84bfed1be16dfba1b22060", WordSamples.TransactionHash)]
    public void HexToUInt256Values(string Text, string Expected)
    {
        // Act
        UInt256 Value = Text.AsSpan().HexToUInt256();

        // Assert
        Assert.Equal(WordSamples.Number(Expected), Value.ToBigInteger());
    }

    [Fact(DisplayName = "HexToUInt256 Reads A Slice Of A Larger Buffer Without Touching The Rest.")]
    public void HexToUInt256Slice()
    {
        // Arrange: the value sits in the middle of a JSON-like line.
        var Line = "\"value\":\"0xabc\",".ToCharArray();

        var Copy = Line.ToArray();

        // Act
        var Value = ((ReadOnlySpan<char>)Line).Slice(9, 5).HexToUInt256();

        // Assert
        Assert.Equal(new UInt256(0xabc), Value);

        Assert.Equal(Copy, Line);
    }

    [Fact(DisplayName = "HexToUInt256 Rejects A Character Span With More Than 64 Digits.")]
    public void HexToUInt256Long()
    {
        // Arrange
        var Text = $"0x1{new string('0', 64)}";

        // Assert
        Assert.Throws<ArgumentException>(() => Text.AsSpan().HexToUInt256());
    }

    [Theory(DisplayName = "HexToUInt256 Rejects A Character Span That Is Too Short, Unprefixed Or Not Hexadecimal.")]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("1234")]
    [InlineData("0xzz")]
    public void HexToUInt256Malformed(string Text)
    {
        // Assert
        Assert.Throws<FormatException>(() => Text.AsSpan().HexToUInt256());
    }

    [Fact(DisplayName = "HexToInt256 Returns An Int256.")]
    public void HexToInt256ReturnsInt256()
    {
        // Arrange: a fresh string, because HexToBytes aligns its input in place.
        var Text = new string("0xfffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffe".AsSpan());

        // Act
        var Value = Text.AsSpan().HexToInt256();

        // Assert
        Assert.IsType<Int256>(Value);

        Assert.Equal((Int256)(-2), Value);
    }
}
