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
    [InlineData("\"0x\\u0067\"")]
    public void GetHexUInt256BadDigit(string Json)
    {
        // Assert
        Assert.Throws<FormatException>(() => Read(Json));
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
}
