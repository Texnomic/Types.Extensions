namespace Texnomic.Types.Extensions.Tests;

public class JsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters =
        {
            new HexBigIntegerJsonConverter(),
            new HexByteArrayJsonConverter(),
        },
    };

    [Theory]
    [InlineData("\"0x0\"", "0")]
    [InlineData("\"0x1\"", "1")]
    [InlineData("\"0xff\"", "255")]
    [InlineData("\"0x1a\"", "26")]
    public void BigInteger_DeserializesFromHex(string Json, string Expected)
    {
        var Actual = JsonSerializer.Deserialize<BigInteger>(Json, Options);
        Assert.Equal(BigInteger.Parse(Expected, System.Globalization.CultureInfo.InvariantCulture), Actual);
    }

    [Theory]
    [InlineData("0", "\"0x0\"")]
    [InlineData("1", "\"0x1\"")]
    [InlineData("255", "\"0xff\"")]
    [InlineData("26", "\"0x1a\"")]
    public void BigInteger_SerializesAsHex(string Number, string ExpectedJson)
    {
        var Value = BigInteger.Parse(Number, System.Globalization.CultureInfo.InvariantCulture);
        var Actual = JsonSerializer.Serialize(Value, Options);
        Assert.Equal(ExpectedJson, Actual);
    }

    [Fact]
    public void BigInteger_RoundTripsMaxUInt256()
    {
        var Original = (BigInteger.One << 256) - 1;
        var Json = JsonSerializer.Serialize(Original, Options);
        var RoundTrip = JsonSerializer.Deserialize<BigInteger>(Json, Options);
        Assert.Equal(Original, RoundTrip);
    }

    [Theory]
    [InlineData("\"0xdeadbeef\"", new byte[] { 0xde, 0xad, 0xbe, 0xef })]
    [InlineData("\"0x\"", new byte[0])]
    [InlineData("\"0x00\"", new byte[] { 0x00 })]
    public void ByteArray_DeserializesFromHex(string Json, byte[] Expected)
    {
        var Actual = JsonSerializer.Deserialize<byte[]>(Json, Options);
        Assert.Equal(Expected, Actual);
    }

    [Fact]
    public void ByteArray_SerializesAsHex()
    {
        byte[] Value = [0xde, 0xad, 0xbe, 0xef];
        var Json = JsonSerializer.Serialize(Value, Options);
        Assert.Equal("\"0xdeadbeef\"", Json);
    }

    [Fact]
    public void ByteArray_RoundTrips()
    {
        var Original = Enumerable.Range(0, 256).Select(I => (byte)I).ToArray();
        var Json = JsonSerializer.Serialize(Original, Options);
        var RoundTrip = JsonSerializer.Deserialize<byte[]>(Json, Options);
        Assert.Equal(Original, RoundTrip);
    }
}
