namespace Texnomic.Types.Extensions.Tests;

public sealed class Utf8JsonReaderExtensionsTests
{
    [Theory(DisplayName = "GetHexUInt256 Reads A Prefixed String Token.")]
    [InlineData("\"0x\"", "0")]
    [InlineData("\"0x0\"", "0")]
    [InlineData("\"0x1\"", "1")]
    [InlineData("\"0X1a\"", "1a")]
    [InlineData("\"0x00ff\"", "ff")]
    [InlineData("\"0x5c504ed432cb51138bcf09aa5e8a410dd4a1e204ef84bfed1be16dfba1b22060\"", WordSamples.TransactionHash)]
    public void GetHexUInt256String(string Json, string Expected)
    {
        // Act
        var Value = Read(Json);

        // Assert
        Assert.Equal(WordSamples.Number(Expected), Value.ToBigInteger());
    }

    [Fact(DisplayName = "GetHexUInt256 Reads A Property Name Token.")]
    public void GetHexUInt256PropertyName()
    {
        // Arrange: a storage dump keyed by slot, as debug_storageRangeAt-style results are.
        var Reader = new Utf8JsonReader("""{"0x2a":"0x1"}"""u8);

        Reader.Read();

        Reader.Read();

        // Act
        var Key = Reader.GetHexUInt256();

        Reader.Read();

        var Value = Reader.GetHexUInt256();

        // Assert
        Assert.Equal(new UInt256(42), Key);

        Assert.Equal(UInt256.One, Value);
    }

    [Theory(DisplayName = "GetHexUInt256 Rejects A Token That Is Not A String.")]
    [InlineData("26")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("[]")]
    public void GetHexUInt256WrongToken(string Json)
    {
        // Assert
        Assert.Throws<InvalidOperationException>(() => Read(Json));
    }

    [Theory(DisplayName = "GetHexUInt256 Rejects A String Without The Prefix.")]
    [InlineData("\"\"")]
    [InlineData("\"0\"")]
    [InlineData("\"1234\"")]
    [InlineData("\"x1\"")]
    [InlineData("\"001\"")]
    public void GetHexUInt256MissingPrefix(string Json)
    {
        // Assert
        Assert.Throws<FormatException>(() => Read(Json));
    }

    [Theory(DisplayName = "GetHexUInt256 Rejects A Character That Is Not A Hexadecimal Digit.")]
    [InlineData("\"0xg\"")]
    [InlineData("\"0x12 34\"")]
    [InlineData("\"0x\\u0031\"")]
    public void GetHexUInt256BadDigit(string Json)
    {
        // Assert
        Assert.Throws<FormatException>(() => Read(Json));
    }

    [Fact(DisplayName = "GetHexUInt256 Rejects More Than 64 Digits.")]
    public void GetHexUInt256Long()
    {
        // Arrange
        var Json = $"\"0x1{new string('0', 64)}\"";

        // Assert
        Assert.Throws<ArgumentException>(() => Read(Json));
    }

    [Fact(DisplayName = "GetHexUInt256 Is Not Affected By A Pooled String That GetHexBytes Aligned In Place.")]
    public void GetHexUInt256IgnoresPool()
    {
        // Arrange: GetHexBytes reads through the shared string pool and aligns the odd-length
        // "0x7" in place, by design. GetHexUInt256 parses the token's bytes and never sees it.
        const string Json = "\"0x7\"";

        var Reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(Json));

        Reader.Read();

        var Bytes = Reader.GetHexBytes();

        // Act
        var Value = Read(Json);

        // Assert
        Assert.Equal([0x07], Bytes);

        Assert.Equal(new UInt256(7), Value);
    }

    private static UInt256 Read(string Json)
    {
        var Reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(Json));

        Reader.Read();

        return Reader.GetHexUInt256();
    }

    [Theory(DisplayName = "GetHexInt256 Takes The Sign From Bit 255 Of The Full Word.")]
    [InlineData("\"0xff\"", "255")]
    [InlineData("\"0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff\"", "-1")]
    public void GetHexInt256FullWidth(string Json, string Expected)
    {
        // Arrange
        var Reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(Json));

        Reader.Read();

        // Act
        var Value = Reader.GetHexInt256();

        // Assert
        Assert.Equal(BigInteger.Parse(Expected, CultureInfo.InvariantCulture), Value);
    }
}
