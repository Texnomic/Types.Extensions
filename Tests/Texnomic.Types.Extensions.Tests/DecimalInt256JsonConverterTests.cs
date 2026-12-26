namespace Texnomic.Types.Extensions.Tests;

public sealed class DecimalInt256JsonConverterTests
{
    private const string Smallest = "-57896044618658097711785492504343953926634992332820282019728792003956564819968";

    private const string Largest = "57896044618658097711785492504343953926634992332820282019728792003956564819967";

    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new DecimalInt256JsonConverter() },
    };

    private sealed record Holder(Int256 Value);

    [Theory(DisplayName = "Write Emits A Decimal String And Read Takes It Back.")]
    [InlineData("0")]
    [InlineData("255")]
    [InlineData("-1")]
    [InlineData("-128")]
    [InlineData("1000000000000000000")]
    [InlineData(Smallest)]
    [InlineData(Largest)]
    public void WriteAndReadBack(string Number)
    {
        // Arrange
        var Value = Int256.FromBigInteger(BigInteger.Parse(Number, CultureInfo.InvariantCulture));

        // Act
        var Json = JsonSerializer.Serialize(Value, Options);

        var Back = JsonSerializer.Deserialize<Int256>(Json, Options);

        // Assert
        Assert.Equal($"\"{Number}\"", Json);

        Assert.Equal(Value, Back);
    }

    [Fact(DisplayName = "Random Values Round-Trip Through The Decimal String.")]
    public void RandomRoundTrip()
    {
        // Arrange
        var Random = new Random(6101);

        for (var Iteration = 0; Iteration < 2000; Iteration++)
        {
            var Source = new byte[Random.Next(1, 33)];

            Random.NextBytes(Source);

            var Number = new BigInteger(Source, isUnsigned: false, isBigEndian: true);

            var Value = Int256.FromBigInteger(Number);

            // Act
            var Json = JsonSerializer.Serialize(Value, Options);

            var Back = JsonSerializer.Deserialize<Int256>(Json, Options);

            // Assert
            if (Json != $"\"{Number.ToString(CultureInfo.InvariantCulture)}\"" || Back != Value)
                Assert.Fail($"{Number} wrote {Json} and did not round-trip.");
        }
    }

    [Theory(DisplayName = "Read Accepts Leading Zeros And Minus Zero.")]
    [InlineData("\"007\"", "7")]
    [InlineData("\"-0\"", "0")]
    [InlineData("\"-007\"", "-7")]
    [InlineData("\"\\u002d5\"", "-5")]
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
    [InlineData("1.5")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("\"\"")]
    [InlineData("\"-\"")]
    [InlineData("\"+5\"")]
    [InlineData("\" 5\"")]
    [InlineData("\"5 \"")]
    [InlineData("\"1,000\"")]
    [InlineData("\"1.0\"")]
    [InlineData("\"1e3\"")]
    [InlineData("\"--5\"")]
    [InlineData("\"5-\"")]
    [InlineData("\"0x5\"")]
    [InlineData("\"0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff\"")]
    [InlineData("\"ff\"")]
    [InlineData("\"\u0665\"")]
    [InlineData("\"57896044618658097711785492504343953926634992332820282019728792003956564819968\"")]
    [InlineData("\"-57896044618658097711785492504343953926634992332820282019728792003956564819969\"")]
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

        var Many = JsonSerializer.Serialize(Values, Options);

        // Assert
        Assert.Equal("{\"Value\":\"-2\"}", Json);

        Assert.Equal(Source, Back);

        Assert.Equal($"[\"0\",\"-1\",\"{Largest}\"]", Many);

        Assert.Equal(Values, JsonSerializer.Deserialize<Int256[]>(Many, Options));
    }

    [Fact(DisplayName = "The Written Text Does Not Depend On The Current Culture.")]
    public void CultureIndependent()
    {
        // Arrange
        var Tilde = (CultureInfo)CultureInfo.InvariantCulture.Clone();

        Tilde.NumberFormat.NegativeSign = "~";

        var Previous = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = Tilde;

            // Act
            var Json = JsonSerializer.Serialize((Int256)(-5), Options);

            // Assert
            Assert.Equal("\"-5\"", Json);

            Assert.Equal((Int256)(-5), JsonSerializer.Deserialize<Int256>("\"-5\"", Options));

            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Int256>("\"~5\"", Options));
        }
        finally
        {
            CultureInfo.CurrentCulture = Previous;
        }
    }
}
