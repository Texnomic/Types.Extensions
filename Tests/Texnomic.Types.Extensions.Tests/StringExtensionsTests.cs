namespace Texnomic.Types.Extensions.Tests;

public sealed class StringExtensionsTests
{
    [Theory(DisplayName = "HexToUInt256 Parses A Prefixed String Of Up To 64 Digits.")]
    [InlineData("0x0", "0")]
    [InlineData("0x1", "1")]
    [InlineData("0xabc", "abc")]
    [InlineData("0xABC", "abc")]
    [InlineData("0Xabc", "abc")]
    [InlineData("0xde0b6b3a7640000", "de0b6b3a7640000")]
    [InlineData("0x00000000000000000000000000000000000000000000000000000000000000ff", "ff")]
    [InlineData("0x5c504ed432cb51138bcf09aa5e8a410dd4a1e204ef84bfed1be16dfba1b22060", WordSamples.TransactionHash)]
    [InlineData("0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    public void HexToUInt256Values(string Text, string Expected)
    {
        // Act
        UInt256 Value = Text.HexToUInt256();

        // Assert
        Assert.Equal(WordSamples.Number(Expected), Value.ToBigInteger());
    }

    [Fact(DisplayName = "HexToUInt256 Does Not Modify An Odd-Length String.")]
    public void HexToUInt256LeavesInput()
    {
        // Arrange: a string built at run time, so no literal is shared with another test.
        var Text = new string(['0', 'x', 'a', 'b', 'c']);

        // Act
        var Value = Text.HexToUInt256();

        // Assert
        Assert.Equal(new UInt256(0xabc), Value);

        Assert.Equal("0xabc", Text);
    }

    [Fact(DisplayName = "HexToBytes Aligns An Odd-Length String In Place, By Design.")]
    public void HexToBytesAlignsInPlace()
    {
        // Arrange: this pins deliberate behaviour. HexToBytes pads an odd-length payload by
        // overwriting the 'x' of the prefix with '0' in the caller's memory, to avoid an
        // allocation. It is intentional and recorded in docs/decisions/0002-uint256-helpers.md;
        // it is not a bug to fix.
        var Text = new string(['0', 'x', 'a', 'b', 'c']);

        // Act
        var Bytes = Text.HexToBytes();

        // Assert
        Assert.Equal([0x0a, 0xbc], Bytes);

        Assert.Equal("00abc", Text);
    }

    [Fact(DisplayName = "HexToUInt256 Still Parses A String That HexToBytes Has Aligned In Place.")]
    public void HexToUInt256AfterAlignment()
    {
        // Arrange: after HexToBytes the same string reads "00abc". HexToUInt256 accepts "00" as
        // a prefix precisely so that this keeps working.
        var Text = new string(['0', 'x', 'a', 'b', 'c']);

        _ = Text.HexToBytes();

        // Act
        var Value = Text.HexToUInt256();

        // Assert
        Assert.Equal(new UInt256(0xabc), Value);
    }

    [Fact(DisplayName = "HexToUInt256 Rejects More Than 64 Digits.")]
    public void HexToUInt256Long()
    {
        // Arrange: 65 digits, a leading zero included.
        var Text = $"0x0{new string('f', 64)}";

        // Assert
        Assert.Throws<ArgumentException>(() => Text.HexToUInt256());
    }

    [Theory(DisplayName = "HexToUInt256 Rejects Text That Does Not Start With 0x, 0X Or 00.")]
    [InlineData("1234")]
    [InlineData("ab")]
    [InlineData("x1")]
    [InlineData("1x00")]
    [InlineData("0b11")]
    public void HexToUInt256MissingPrefix(string Text)
    {
        // Assert: "1234" used to read as 0x34, with the first two characters dropped unseen.
        Assert.Throws<FormatException>(() => Text.HexToUInt256());
    }

    [Theory(DisplayName = "HexToUInt256 Rejects Text That Is Too Short Or Has A Character That Is Not A Hexadecimal Digit.")]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("0xg")]
    [InlineData("0x12 34")]
    [InlineData("0x-1")]
    public void HexToUInt256Malformed(string Text)
    {
        // Assert
        Assert.Throws<FormatException>(() => Text.HexToUInt256());
    }

    [Fact(DisplayName = "HexToBigDecimal Still Accepts Values Wider Than 256 Bits.")]
    public void HexToBigDecimalWide()
    {
        // Arrange: 66 digits, 264 bits.
        var Text = $"0x{new string('f', 66)}";

        // Act
        var Value = Text.HexToBigDecimal();

        // Assert
        Assert.Equal(new BigDecimal((BigInteger.One << 264) - 1), Value);
    }

    [Theory(DisplayName = "HexToInt256 Takes The Sign From Bit 255 Of The Full Word.")]
    [InlineData("0xff", "255")]
    [InlineData("0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "-1")]
    [InlineData("0x8000000000000000000000000000000000000000000000000000000000000000", "-57896044618658097711785492504343953926634992332820282019728792003956564819968")]
    public void HexToInt256FullWidth(string Text, string Expected)
    {
        // Arrange: a copy, because HexToInt256 goes through HexToBytes, which may align in place.
        var Copy = new string(Text.AsSpan());

        // Act
        var Value = Copy.HexToInt256();

        var FromSpan = new string(Text.AsSpan()).AsSpan().HexToInt256();

        // Assert
        Assert.Equal(BigInteger.Parse(Expected, CultureInfo.InvariantCulture), Value);

        Assert.Equal(Value, FromSpan);
    }

    [Fact(DisplayName = "HexToInt256 Returns An Int256.")]
    public void HexToInt256ReturnsInt256()
    {
        // Arrange: a fresh string, because HexToBytes aligns its input in place.
        var Text = new string("0xfffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffe".AsSpan());

        // Act
        var Value = Text.HexToInt256();

        // Assert
        Assert.IsType<Int256>(Value);

        Assert.Equal((Int256)(-2), Value);
    }

    [Theory(DisplayName = "HexToUInt256 And HexToInt256 Reject A Bare Prefix.")]
    [InlineData("0x")]
    [InlineData("0X")]
    [InlineData("00")]
    public void BarePrefix(string Text)
    {
        // Assert: fresh strings, because HexToBytes aligns its input in place.
        Assert.Throws<FormatException>(() => new string(Text.AsSpan()).HexToUInt256());

        Assert.Throws<FormatException>(() => new string(Text.AsSpan()).AsSpan().HexToUInt256());

        if (Text is not "00")
        {
            Assert.Throws<FormatException>(() => new string(Text.AsSpan()).HexToInt256());

            Assert.Throws<FormatException>(() => new string(Text.AsSpan()).AsSpan().HexToInt256());
        }
    }

    [Fact(DisplayName = "The Byte And Any-Length Helpers Still Read A Bare Prefix As Empty.")]
    public void BarePrefixElsewhere()
    {
        // Assert: empty data is a real answer from a node; only the fixed-width word members reject it.
        Assert.Empty(new string("0x".AsSpan()).HexToBytes());

        Assert.Equal(UInt256.Zero, Array.Empty<byte>().ToUInt256());

        Assert.Equal(Int256.Zero, Array.Empty<byte>().ToInt256());

        Assert.True(UInt256.TryParse("0x0", CultureInfo.InvariantCulture, out _));

        Assert.False(UInt256.TryParse("0x", CultureInfo.InvariantCulture, out _));
    }
}
