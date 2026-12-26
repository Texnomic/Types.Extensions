namespace Texnomic.Types.Extensions.Tests;

public sealed class HexInt256JsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new HexInt256JsonConverter() },
    };

    private sealed record Holder(Int256 Value);

    [Theory(DisplayName = "Write Emits The Full Two's Complement Word.")]
    [InlineData("0", "0000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("255", "00000000000000000000000000000000000000000000000000000000000000ff")]
    [InlineData("-1", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    [InlineData("-128", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff80")]
    [InlineData("-57896044618658097711785492504343953926634992332820282019728792003956564819968", "8000000000000000000000000000000000000000000000000000000000000000")]
    [InlineData("57896044618658097711785492504343953926634992332820282019728792003956564819967", "7fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    public void WriteAndReadBack(string Number, string Word)
    {
        // Arrange
        var Value = Int256.FromBigInteger(BigInteger.Parse(Number, CultureInfo.InvariantCulture));

        // Act
        var Json = JsonSerializer.Serialize(Value, Options);

        var Back = JsonSerializer.Deserialize<Int256>(Json, Options);

        // Assert
        Assert.Equal($"\"0x{Word}\"", Json);

        Assert.Equal(Value, Back);
    }

    [Theory(DisplayName = "Read Zero-Extends A Short Word And Accepts Either Letter Case.")]
    [InlineData("\"0xff\"", "255")]
    [InlineData("\"0XFF\"", "255")]
    [InlineData("\"0x\"", "0")]
    [InlineData("\"0x0\"", "0")]
    [InlineData("\"0xFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFFF\"", "-1")]
    [InlineData("\"0x\\u0066f\"", "255")]
    public void ReadLenient(string Json, string Expected)
    {
        // Act
        var Value = JsonSerializer.Deserialize<Int256>(Json, Options);

        // Assert
        Assert.Equal(BigInteger.Parse(Expected, CultureInfo.InvariantCulture), Value.ToBigInteger());
    }

    [Theory(DisplayName = "Read Rejects Every Malformed Value With JsonException.")]
    [InlineData("255")]
    [InlineData("-1")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("\"\"")]
    [InlineData("\"ff\"")]
    [InlineData("\"255\"")]
    [InlineData("\"-1\"")]
    [InlineData("\"-0x1\"")]
    [InlineData("\"0x-1\"")]
    [InlineData("\"0xzz\"")]
    [InlineData("\"0x 1\"")]
    [InlineData("\"0x10000000000000000000000000000000000000000000000000000000000000000\"")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void ReadMalformed(string Json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Int256>(Json, Options));
    }

    [Fact(DisplayName = "The Converter Works For A Property And For A Collection.")]
    public void PropertyAndCollection()
    {
        // Arrange
        var Source = new Holder(-2);

        Int256[] Values = [0, -1, Int256.MaxValue];

        // Act
        var Json = JsonSerializer.Serialize(Source, Options);

        var Back = JsonSerializer.Deserialize<Holder>(Json, Options);

        var Many = JsonSerializer.Deserialize<Int256[]>(JsonSerializer.Serialize(Values, Options), Options);

        // Assert
        Assert.Equal($"{{\"Value\":\"0x{new string('f', 63)}e\"}}", Json);

        Assert.Equal(Source, Back);

        Assert.Equal(Values, Many);
    }

    [Fact(DisplayName = "A Dictionary Keyed By Int256 Round-Trips With The Full Word As Property Name.")]
    public void DictionaryKeyRoundTrip()
    {
        // Arrange
        var Values = new Dictionary<Int256, string>
        {
            [-1] = "minus one",
            [255] = "positive",
            [Int256.MinValue] = "smallest",
        };

        // Act
        var Json = JsonSerializer.Serialize(Values, Options);

        var Back = JsonSerializer.Deserialize<Dictionary<Int256, string>>(Json, Options);

        var Short = JsonSerializer.Deserialize<Dictionary<Int256, string>>("{\"0xff\":\"x\"}", Options);

        // Assert
        Assert.Equal($"{{\"0x{new string('f', 64)}\":\"minus one\",\"0x{new string('0', 62)}ff\":\"positive\",\"0x8{new string('0', 63)}\":\"smallest\"}}", Json);

        Assert.Equal(Values, Back);

        Assert.Equal((Int256)255, Assert.Single(Short).Key);

        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Dictionary<Int256, string>>("{\"-1\":\"x\"}", Options));
    }
}
