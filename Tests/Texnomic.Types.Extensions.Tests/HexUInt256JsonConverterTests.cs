namespace Texnomic.Types.Extensions.Tests;

public sealed class HexUInt256JsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters =
        {
            new HexUInt256JsonConverter(),
            new HexBigIntegerJsonConverter(),
        },
    };

    [Theory(DisplayName = "A Quantity Deserializes To The Word It Names.")]
    [InlineData("\"0x0\"", "0")]
    [InlineData("\"0x1\"", "1")]
    [InlineData("\"0x1a\"", "26")]
    [InlineData("\"0xde0b6b3a7640000\"", "1000000000000000000")]
    [InlineData("\"0x00ff\"", "255")]
    [InlineData("\"0XFF\"", "255")]
    [InlineData("\"0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff\"", "115792089237316195423570985008687907853269984665640564039457584007913129639935")]
    public void Deserializes(string Json, string Expected)
    {
        // Act
        var Value = JsonSerializer.Deserialize<UInt256>(Json, Options);

        // Assert
        Assert.Equal(BigInteger.Parse(Expected, CultureInfo.InvariantCulture), Value.ToBigInteger());
    }

    [Theory(DisplayName = "A Word Serializes As A Quantity: Prefixed, Lowercase, No Leading Zeros.")]
    [InlineData("0", "\"0x0\"")]
    [InlineData("1", "\"0x1\"")]
    [InlineData("255", "\"0xff\"")]
    [InlineData("1000000000000000000", "\"0xde0b6b3a7640000\"")]
    [InlineData("115792089237316195423570985008687907853269984665640564039457584007913129639935", "\"0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff\"")]
    public void Serializes(string Number, string ExpectedJson)
    {
        // Arrange
        var Value = UInt256.Parse(Number, CultureInfo.InvariantCulture);

        // Act
        var Json = JsonSerializer.Serialize(Value, Options);

        // Assert
        Assert.Equal(ExpectedJson, Json);
    }

    [Fact(DisplayName = "A Record With Word Fields Round-Trips.")]
    public void RoundTripsInsideARecord()
    {
        // Arrange: the balance and nonce fields of an eth_getProof account, as quantities.
        const string Json = """{"Balance":"0x8ac7230489e80000","Nonce":"0x2a"}""";

        // Act
        var Account = JsonSerializer.Deserialize<AccountState>(Json, Options);

        var Back = JsonSerializer.Serialize(Account, Options);

        // Assert
        Assert.Equal(new UInt256(10_000_000_000_000_000_000), Account.Balance);

        Assert.Equal(new UInt256(42), Account.Nonce);

        Assert.Equal(Json, Back);
    }

    [Theory(DisplayName = "Anything That Is Not A Prefixed Hexadecimal String Of Up To 64 Digits Is A JsonException.")]
    [InlineData("26")]
    [InlineData("null")]
    [InlineData("true")]
    [InlineData("\"\"")]
    [InlineData("\"0\"")]
    [InlineData("\"1234\"")]
    [InlineData("\"0xzz\"")]
    [InlineData("\"0x10000000000000000000000000000000000000000000000000000000000000000\"")]
    public void RejectsMalformed(string Json)
    {
        // Assert: a number, null, a boolean, an empty string, one character, a missing prefix,
        // a bad digit, and 65 digits.
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<UInt256>(Json, Options));
    }

    [Theory(DisplayName = "A Bare Prefix Is Rejected With A FormatException Inside The JsonException.")]
    [InlineData("\"0x\"")]
    [InlineData("\"0X\"")]
    public void PrefixOnlyIsRejected(string Json)
    {
        // Act
        var Error = Record.Exception(() => JsonSerializer.Deserialize<UInt256>(Json, Options));

        // Assert
        Assert.IsType<JsonException>(Error);

        Assert.IsType<FormatException>(Error.InnerException);
    }

    [Fact(DisplayName = "A Rejected Value Carries The Cause As The Inner Exception.")]
    public void RejectionCause()
    {
        // Act
        var Error = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<UInt256>("\"1234\"", Options));

        // Assert
        Assert.IsType<FormatException>(Error.InnerException);
    }

    [Theory(DisplayName = "The BigInteger And Byte Array Converters Report A Malformed String As A JsonException.")]
    [InlineData("\"0xzz\"", typeof(FormatException))]
    [InlineData("\"\"", typeof(ArgumentOutOfRangeException))]
    [InlineData("\"0\"", typeof(IndexOutOfRangeException))]
    public void OtherConvertersRejectMalformed(string Json, Type Cause)
    {
        // Arrange
        var ByteOptions = new JsonSerializerOptions { Converters = { new HexByteArrayJsonConverter() } };

        // Act
        var FromBigInteger = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<BigInteger>(Json, Options));

        var FromBytes = Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<byte[]>(Json, ByteOptions));

        // Assert
        Assert.IsType(Cause, FromBigInteger.InnerException);

        Assert.IsType(Cause, FromBytes.InnerException);
    }

    [Fact(DisplayName = "The BigInteger Converter Writes The Same Text For The Same Value.")]
    public void MatchesBigIntegerConverter()
    {
        // Arrange
        BigInteger[] Values = [BigInteger.Zero, BigInteger.One, 255, BigInteger.Pow(10, 18), (BigInteger.One << 256) - 1];

        foreach (var Value in Values)
        {
            // Act
            var FromBigInteger = JsonSerializer.Serialize(Value, Options);

            var FromWord = JsonSerializer.Serialize(UInt256.FromBigInteger(Value), Options);

            // Assert
            Assert.Equal(FromBigInteger, FromWord);
        }
    }

    [Fact(DisplayName = "The BigInteger Converter Still Reads Values Wider Than 256 Bits.")]
    public void BigIntegerConverterUnbounded()
    {
        // Arrange: 80 digits, 320 bits.
        var Json = $"\"0x{new string('f', 80)}\"";

        // Act
        var Value = JsonSerializer.Deserialize<BigInteger>(Json, Options);

        var Back = JsonSerializer.Serialize(Value, Options);

        // Assert
        Assert.Equal((BigInteger.One << 320) - 1, Value);

        Assert.Equal(Json, Back);
    }

    private sealed record AccountState(UInt256 Balance, UInt256 Nonce);
}
