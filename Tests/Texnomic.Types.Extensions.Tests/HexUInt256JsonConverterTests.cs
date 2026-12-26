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

    [Fact(DisplayName = "A Bare Prefix Reads As Zero.")]
    public void PrefixOnlyIsZero()
    {
        // Act
        var Value = JsonSerializer.Deserialize<UInt256>("\"0x\"", Options);

        // Assert
        Assert.Equal(UInt256.Zero, Value);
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

    [Fact(DisplayName = "A Dictionary Keyed By UInt256 Round-Trips With Hex Property Names.")]
    public void DictionaryKeyRoundTrip()
    {
        // Arrange
        var Words = new Dictionary<UInt256, UInt256>
        {
            [UInt256.Zero] = new UInt256(1),
            [new UInt256(26)] = UInt256.MaxValue,
            [UInt256.MaxValue] = UInt256.Zero,
        };

        var Names = new Dictionary<UInt256, string>
        {
            [new UInt256(255)] = "first",
            [UInt256.One << 200] = "second",
        };

        // Act
        var WordsJson = JsonSerializer.Serialize(Words, Options);

        var NamesJson = JsonSerializer.Serialize(Names, Options);

        // Assert: a key is written exactly as a value is.
        Assert.Equal($"{{\"0x0\":\"0x1\",\"0x1a\":\"0x{new string('f', 64)}\",\"0x{new string('f', 64)}\":\"0x0\"}}", WordsJson);

        Assert.Equal($"{{\"0xff\":\"first\",\"0x1{new string('0', 50)}\":\"second\"}}", NamesJson);

        Assert.Equal(Words, JsonSerializer.Deserialize<Dictionary<UInt256, UInt256>>(WordsJson, Options));

        Assert.Equal(Names, JsonSerializer.Deserialize<Dictionary<UInt256, string>>(NamesJson, Options));
    }

    [Theory(DisplayName = "A Dictionary Key Reads In Either Letter Case, With Leading Zeros, And As A Padded 64-Digit Word.")]
    [InlineData("0x1a", "26")]
    [InlineData("0X1A", "26")]
    [InlineData("0x001a", "26")]
    [InlineData("0x000000000000000000000000000000000000000000000000000000000000001a", "26")]
    [InlineData("0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "115792089237316195423570985008687907853269984665640564039457584007913129639935")]
    [InlineData("0x\\u0031a", "26")]
    public void DictionaryKeyForms(string Name, string Expected)
    {
        // Act
        var Read = JsonSerializer.Deserialize<Dictionary<UInt256, string>>($"{{\"{Name}\":\"x\"}}", Options);

        // Assert
        var Key = Assert.Single(Read).Key;

        Assert.Equal(BigInteger.Parse(Expected, CultureInfo.InvariantCulture), Key.ToBigInteger());
    }

    [Theory(DisplayName = "A Malformed Dictionary Key Is Rejected With JsonException, A Decimal Name Included.")]
    [InlineData("26")]
    [InlineData("1a")]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("x1a")]
    [InlineData("-0x1")]
    [InlineData("0xzz")]
    [InlineData("0x 1")]
    [InlineData("0x10000000000000000000000000000000000000000000000000000000000000000")]
    public void DictionaryKeyMalformed(string Name)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Dictionary<UInt256, string>>($"{{\"{Name}\":\"x\"}}", Options));
    }

    [Fact(DisplayName = "Two Spellings Of One Key In The Same Object Are The Same Key.")]
    public void DictionaryKeyDuplicateSpellings()
    {
        // Act: System.Text.Json keeps the last value for a repeated key.
        var Read = JsonSerializer.Deserialize<Dictionary<UInt256, string>>("{\"0x1a\":\"first\",\"0x001A\":\"second\"}", Options);

        // Assert
        Assert.Equal("second", Assert.Single(Read).Value);
    }
}
