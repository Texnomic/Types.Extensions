namespace Texnomic.Types.Extensions.Tests;

public sealed class Utf8JsonReaderExtensionsTests
{
    [Theory(DisplayName = "GetHexUInt256 Reads A Prefixed String Token.")]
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
        // Act
        var Error = Assert.Throws<JsonException>(() => Read(Json));

        // Assert
        Assert.IsType<InvalidOperationException>(Error.InnerException);
    }

    [Theory(DisplayName = "GetHexUInt256 Rejects A String Without The Prefix.")]
    [InlineData("\"\"")]
    [InlineData("\"0\"")]
    [InlineData("\"1234\"")]
    [InlineData("\"x1\"")]
    [InlineData("\"001\"")]
    public void GetHexUInt256MissingPrefix(string Json)
    {
        // Act
        var Error = Assert.Throws<JsonException>(() => Read(Json));

        // Assert
        Assert.IsType<FormatException>(Error.InnerException);
    }

    [Theory(DisplayName = "GetHexUInt256 Rejects A Character That Is Not A Hexadecimal Digit.")]
    [InlineData("\"0xg\"")]
    [InlineData("\"0x12 34\"")]
    [InlineData("\"0x\\u0067\"")]
    public void GetHexUInt256BadDigit(string Json)
    {
        // Act
        var Error = Assert.Throws<JsonException>(() => Read(Json));

        // Assert
        Assert.IsType<FormatException>(Error.InnerException);
    }

    [Theory(DisplayName = "GetHexUInt256 Decodes JSON Escape Sequences Before Parsing.")]
    [InlineData("\"0x\\u0031\"", "1")]
    [InlineData("\"\\u0030\\u0078ff\"", "ff")]
    [InlineData("\"0\\u0058\\u0041\"", "a")]
    public void GetHexUInt256Escaped(string Json, string Expected)
    {
        // Act: "\u0031" is the digit 1, "\u0030\u0078" is the prefix, "\u0058\u0041" is "XA".
        var Value = Read(Json);

        // Assert
        Assert.Equal(WordSamples.Number(Expected), Value.ToBigInteger());
    }

    [Fact(DisplayName = "GetHexUInt256 Reads The Largest Word Written Entirely In Escape Sequences.")]
    public void GetHexUInt256FullyEscaped()
    {
        // Arrange: the prefix and 64 digits, each character as a six-byte escape.
        var Text = $"0x{new string('f', 64)}";

        var Json = $"\"{string.Concat(Text.Select(Character => $"\\u{(int)Character:x4}"))}\"";

        // Act
        var Value = Read(Json);

        // Assert
        Assert.Equal(UInt256.MaxValue, Value);
    }

    [Fact(DisplayName = "GetHexUInt256 Reads A Value Split Across Two Buffer Segments.")]
    public void GetHexUInt256Segmented()
    {
        // Arrange: the token "0xabcdef" cut in the middle, as a pipe or stream delivers it.
        var First = new Segment(Encoding.UTF8.GetBytes("\"0xab"));

        var Last = First.Append(Encoding.UTF8.GetBytes("cdef\""));

        var Sequence = new ReadOnlySequence<byte>(First, 0, Last, Last.Memory.Length);

        var Reader = new Utf8JsonReader(Sequence);

        Reader.Read();

        // Act
        var Value = Reader.GetHexUInt256();

        // Assert
        Assert.True(Reader.HasValueSequence);

        Assert.Equal(new UInt256(0xabcdef), Value);
    }

    [Fact(DisplayName = "GetHexUInt256 Rejects More Than 64 Digits.")]
    public void GetHexUInt256Long()
    {
        // Arrange
        var Json = $"\"0x1{new string('0', 64)}\"";

        // Act
        var Error = Assert.Throws<JsonException>(() => Read(Json));

        // Assert
        Assert.IsType<ArgumentException>(Error.InnerException);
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

    [Theory(DisplayName = "GetHexInt256 Rejects What GetHexUInt256 Rejects, As A JsonException.")]
    [InlineData("26")]
    [InlineData("null")]
    [InlineData("\"\"")]
    [InlineData("\"0\"")]
    [InlineData("\"1234\"")]
    [InlineData("\"0xzz\"")]
    [InlineData("\"0x10000000000000000000000000000000000000000000000000000000000000000\"")]
    public void GetHexInt256Malformed(string Json)
    {
        // Assert: a number used to read as 0 and "1234" as 0x34.
        Assert.Throws<JsonException>(() =>
        {
            var Reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(Json));

            Reader.Read();

            return Reader.GetHexInt256();
        });
    }

    [Theory(DisplayName = "Every Hex Reader Reports A Failure As A JsonException With The Cause Inside.")]
    [InlineData("GetHexBytes", "\"0xzz\"", typeof(FormatException))]
    [InlineData("GetHexBytes", "\"\"", typeof(ArgumentOutOfRangeException))]
    [InlineData("GetHexBytes", "\"0\"", typeof(IndexOutOfRangeException))]
    [InlineData("GetHexBigDecimal", "\"0xzz\"", typeof(FormatException))]
    [InlineData("GetHexBigDecimal", "\"\"", typeof(ArgumentOutOfRangeException))]
    [InlineData("GetHexBigDecimalScaled", "\"0xzz\"", typeof(FormatException))]
    [InlineData("GetHexUInt64", "\"0xzz\"", typeof(FormatException))]
    [InlineData("GetHexUInt64", "\"0x10000000000000000\"", typeof(OverflowException))]
    [InlineData("GetHexUInt64", "\"0\"", typeof(IndexOutOfRangeException))]
    [InlineData("GetHexInt64", "\"0xzz\"", typeof(FormatException))]
    [InlineData("GetHexInt64", "\"0x10000000000000000\"", typeof(OverflowException))]
    [InlineData("GetHexUInt32", "\"0xzz\"", typeof(FormatException))]
    [InlineData("GetHexUInt32", "\"0x100000000\"", typeof(OverflowException))]
    [InlineData("GetHexUInt32", "\"0x00000000000000000000000000000000000000000000000000000001ffffffff\"", typeof(OverflowException))]
    [InlineData("GetHexUInt32", "\"\"", typeof(ArgumentOutOfRangeException))]
    [InlineData("GetHexInt32", "\"0xzz\"", typeof(FormatException))]
    [InlineData("GetHexInt32", "\"0x100000000\"", typeof(OverflowException))]
    public void ReadersWrapFailures(string Member, string Json, Type Cause)
    {
        // Act: the last GetHexUInt32 row is a 32-byte word too large for 32 bits, as a
        // contract call returns for an out-of-range "decimals".
        var Error = Assert.Throws<JsonException>(() => Call(Member, Json));

        // Assert
        Assert.IsType(Cause, Error.InnerException);
    }

    [Theory(DisplayName = "Every Hex Reader Still Reads A Well-Formed Value.")]
    [InlineData("GetHexBytes", "\"0xdeadbeef\"", "DEADBEEF")]
    [InlineData("GetHexBigDecimal", "\"0xde0b6b3a7640000\"", "1000000000000000000")]
    [InlineData("GetHexBigDecimalScaled", "\"0xde0b6b3a7640000\"", "1")]
    [InlineData("GetHexUInt64", "\"0xffffffffffffffff\"", "18446744073709551615")]
    [InlineData("GetHexInt64", "\"0x7fffffffffffffff\"", "9223372036854775807")]
    [InlineData("GetHexUInt32", "\"0x0000000000000000000000000000000000000000000000000000000000000012\"", "18")]
    [InlineData("GetHexInt32", "\"0x7fffffff\"", "2147483647")]
    public void ReadersReadValues(string Member, string Json, string Expected)
    {
        // Act: the GetHexUInt32 row is the word an ERC-20 "decimals" call returns for 18.
        var Value = Call(Member, Json);

        // Assert
        Assert.Equal(Expected, Value);
    }

    [Theory(DisplayName = "Pinned: The Older Hex Readers Read A Number Token As Zero And Drop An Unchecked Prefix.")]
    [InlineData("GetHexUInt64", "26", "0")]
    [InlineData("GetHexUInt32", "26", "0")]
    [InlineData("GetHexBigDecimal", "26", "0")]
    [InlineData("GetHexBytes", "26", "")]
    [InlineData("GetHexUInt64", "\"1234\"", "52")]
    [InlineData("GetHexUInt32", "\"1234\"", "52")]
    [InlineData("GetHexBigDecimal", "\"1234\"", "52")]
    [InlineData("GetHexBytes", "\"1234\"", "34")]
    public void OlderReadersLeniency(string Member, string Json, string Expected)
    {
        // Act: pre-existing leniency, left unchanged and pinned so that a change is deliberate.
        // The token type is not checked and the first two characters are dropped unseen, so
        // the number 26 reads as zero and "1234" as 0x34. Whether to make these readers strict
        // is a follow-up question in docs/decisions/0002-uint256-helpers.md.
        var Value = Call(Member, Json);

        // Assert
        Assert.Equal(Expected, Value);
    }

    /// <summary>Calls one reader extension on the first token of <paramref name="Json"/> and returns its result as text.</summary>
    private static string Call(string Member, string Json)
    {
        var Reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(Json));

        Reader.Read();

        return Member switch
        {
            "GetHexBytes" => Convert.ToHexString(Reader.GetHexBytes()),
            "GetHexBigDecimal" => Reader.GetHexBigDecimal().WholeValue.ToString(CultureInfo.InvariantCulture),
            "GetHexBigDecimalScaled" => Reader.GetHexBigDecimal(BigInteger.Pow(10, 18)).WholeValue.ToString(CultureInfo.InvariantCulture),
            "GetHexUInt64" => Reader.GetHexUInt64().ToString(CultureInfo.InvariantCulture),
            "GetHexInt64" => Reader.GetHexInt64().ToString(CultureInfo.InvariantCulture),
            "GetHexUInt32" => Reader.GetHexUInt32().ToString(CultureInfo.InvariantCulture),
            "GetHexInt32" => Reader.GetHexInt32().ToString(CultureInfo.InvariantCulture),
            _ => throw new ArgumentException($"Unknown Reader Member {Member}.", nameof(Member)),
        };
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

    private sealed class Segment : ReadOnlySequenceSegment<byte>
    {
        public Segment(ReadOnlyMemory<byte> Memory) => this.Memory = Memory;

        public Segment Append(ReadOnlyMemory<byte> Memory)
        {
            var Next = new Segment(Memory)
            {
                RunningIndex = RunningIndex + this.Memory.Length,
            };

            this.Next = Next;

            return Next;
        }
    }

    [Fact(DisplayName = "GetHexInt256 Returns An Int256.")]
    public void GetHexInt256ReturnsInt256()
    {
        // Arrange
        var Reader = new Utf8JsonReader(Encoding.UTF8.GetBytes("\"0xfffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffe\""));

        Reader.Read();

        // Act
        var Value = Reader.GetHexInt256();

        // Assert
        Assert.IsType<Int256>(Value);

        Assert.Equal((Int256)(-2), Value);
    }

    [Theory(DisplayName = "GetHexUInt256 And GetHexInt256 Reject A Bare Prefix, And GetHexBytes Still Reads It As Empty.")]
    [InlineData("\"0x\"")]
    [InlineData("\"0X\"")]
    public void BarePrefix(string Json)
    {
        // Act
        var Unsigned = Record.Exception(() => Read(Json));

        var Signed = Record.Exception(() =>
        {
            var Reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(Json));

            Reader.Read();

            return Reader.GetHexInt256();
        });

        // Assert
        Assert.IsType<JsonException>(Unsigned);

        Assert.IsType<FormatException>(Unsigned.InnerException);

        Assert.IsType<JsonException>(Signed);

        Assert.Equal(string.Empty, Call("GetHexBytes", Json));
    }
}
