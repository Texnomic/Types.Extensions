namespace Texnomic.Types.Extensions.Tests;

public sealed class ByteSpanExtensionsTests
{
    [Fact(DisplayName = "ToUInt256 Decodes A 32-Byte Span As One Word.")]
    public void ToUInt256Word()
    {
        // Arrange
        Span<byte> Bytes = WordSamples.TransactionHashBytes;

        // Act
        UInt256 Value = Bytes.ToUInt256();

        // Assert
        Assert.Equal(WordSamples.TransactionHashNumber, Value.ToBigInteger());
    }

    [Theory(DisplayName = "ToUInt256 Rejects A Span Longer Than 32 Bytes In Either Byte Order.")]
    [InlineData(true)]
    [InlineData(false)]
    public void ToUInt256Long(bool IsBigEndian)
    {
        // Arrange
        var Bytes = new byte[33];

        // Assert
        Assert.Throws<ArgumentException>(() => ((Span<byte>)Bytes).ToUInt256(IsBigEndian));
    }

    [Fact(DisplayName = "ToBigInteger Decodes An Unsigned Span Longer Than 32 Bytes.")]
    public void ToBigIntegerLong()
    {
        // Arrange
        Span<byte> Bytes = Enumerable.Repeat((byte)0xff, 40).ToArray();

        // Assert
        Assert.Equal((BigInteger.One << 320) - 1, Bytes.ToBigInteger());
    }

    [Fact(DisplayName = "ToUInt256Array Decodes One Word Per 32 Bytes Of A Span.")]
    public void ToUInt256ArrayWords()
    {
        // Arrange
        Span<byte> Bytes = WordSamples.TwoWords;

        // Act
        UInt256[] Words = Bytes.ToUInt256Array();

        // Assert
        Assert.Equal(WordSamples.TwoWordsExpected, Words);
    }

    [Fact(DisplayName = "ToUInt256Array Rejects A Span With A Trailing Partial Word.")]
    public void ToUInt256ArrayPartialWord()
    {
        // Arrange
        var Bytes = new byte[33];

        // Assert
        Assert.Throws<ArgumentException>(() => ((Span<byte>)Bytes).ToUInt256Array());
    }

    [Fact(DisplayName = "TakeWord On A Span Takes A Word Index.")]
    public void TakeWordIndex()
    {
        // Arrange: two words whose bytes are all 1 and all 2.
        Span<byte> Data = Enumerable.Range(0, 64).Select(Index => (byte)((Index / 32) + 1)).ToArray();

        // Act
        var Second = Data.TakeWord(1).ToArray();

        var Skipped = Data.SkipWord().TakeWord().ToArray();

        // Assert
        Assert.Equal(Enumerable.Repeat((byte)2, 32), Second);

        Assert.Equal(Second, Skipped);
    }

    [Theory(DisplayName = "ToInt256 Takes The Sign From Bit 255 Of The Full Word Of A Span.")]
    [InlineData("ff", "255")]
    [InlineData("80", "128")]
    [InlineData("7fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "57896044618658097711785492504343953926634992332820282019728792003956564819967")]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", "-57896044618658097711785492504343953926634992332820282019728792003956564819968")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "-1")]
    [InlineData("fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff9", "-7")]
    public void ToInt256FullWidth(string Hex, string Expected)
    {
        // Arrange: a short input is zero-extended, so one byte 0xff is 255 and not -1.
        Span<byte> Bytes = Convert.FromHexString(Hex);

        // Act
        var Value = Bytes.ToInt256();

        // Assert
        Assert.Equal(BigInteger.Parse(Expected, CultureInfo.InvariantCulture), Value);
    }

    [Fact(DisplayName = "ToInt256 Rejects More Than 32 Bytes Of A Span.")]
    public void ToInt256Long()
    {
        // Arrange
        var Bytes = new byte[33];

        // Assert
        Assert.Throws<ArgumentException>(() => ((Span<byte>)Bytes).ToInt256());
    }

    [Theory(DisplayName = "ToInt32 And ToInt64 Take The Sign Of A Full-Width Or Word-Sized Input And Zero-Extend Any Other Length.")]
    [InlineData("", "0", "0")]
    [InlineData("ff", "255", "255")]
    [InlineData("ffff", "65535", "65535")]
    [InlineData("7fffffff", "2147483647", "2147483647")]
    [InlineData("ffffffff", "-1", "4294967295")]
    [InlineData("80000000", "-2147483648", "2147483648")]
    [InlineData("00ffffffff", null, "4294967295")]
    [InlineData("ffffffffff", null, "1099511627775")]
    [InlineData("7fffffffffffffff", null, "9223372036854775807")]
    [InlineData("ffffffffffffffff", null, "-1")]
    [InlineData("8000000000000000", null, "-9223372036854775808")]
    [InlineData("00ffffffffffffffff", null, null)]
    [InlineData("ffffffffffffffffff", null, null)]
    [InlineData("0000000000000000000000000000000000000000000000000000000000000012", "18", "18")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "-1", "-1")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffff80000000", "-2147483648", "-2147483648")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffff7fffffff", null, "-2147483649")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffff7fffffffffffffff", null, null)]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", null, null)]
    [InlineData("000000000000000000000000000000000000000000000000000000000000000012", "18", "18")]
    public void SignedNarrowDecoders(string Hex, string Expected32, string Expected64)
    {
        // Arrange: a null expectation means OverflowException. The reversed bytes read the same little-endian.
        var BigEndian = Convert.FromHexString(Hex);

        var LittleEndian = BigEndian.Reverse().ToArray();

        // Act
        var Read32 = Record.Exception(() => ((Span<byte>)BigEndian).ToInt32());

        var Read64 = Record.Exception(() => ((Span<byte>)BigEndian).ToInt64());

        // Assert
        if (Expected32 is null)
        {
            Assert.IsType<OverflowException>(Read32);

            Assert.Throws<OverflowException>(() => ((Span<byte>)LittleEndian).ToInt32(IsBigEndian: false));
        }
        else
        {
            Assert.Equal(int.Parse(Expected32, CultureInfo.InvariantCulture), ((Span<byte>)BigEndian).ToInt32());

            Assert.Equal(int.Parse(Expected32, CultureInfo.InvariantCulture), ((Span<byte>)LittleEndian).ToInt32(IsBigEndian: false));
        }

        if (Expected64 is null)
        {
            Assert.IsType<OverflowException>(Read64);

            Assert.Throws<OverflowException>(() => ((Span<byte>)LittleEndian).ToInt64(IsBigEndian: false));
        }
        else
        {
            Assert.Equal(long.Parse(Expected64, CultureInfo.InvariantCulture), ((Span<byte>)BigEndian).ToInt64());

            Assert.Equal(long.Parse(Expected64, CultureInfo.InvariantCulture), ((Span<byte>)LittleEndian).ToInt64(IsBigEndian: false));
        }
    }

    [Fact(DisplayName = "ToUInt32, ToUInt64 And ToBool Read An Unsigned Value Of Any Length.")]
    public void UnsignedNarrowDecoders()
    {
        // Arrange
        var Word = Convert.FromHexString("00000000000000000000000000000000000000000000000000000000ffffffff");

        var AllOnes = Enumerable.Repeat((byte)0xff, 8).ToArray();

        // Assert
        Assert.Equal(uint.MaxValue, ((Span<byte>)Word).ToUInt32());

        Assert.Equal((ulong)uint.MaxValue, ((Span<byte>)Word).ToUInt64());

        Assert.Equal(ulong.MaxValue, ((Span<byte>)AllOnes).ToUInt64());

        Assert.Throws<OverflowException>(() => ((Span<byte>)AllOnes).ToUInt32());

        Assert.Throws<OverflowException>(() => ((Span<byte>)(new byte[] { 1, 0, 0, 0, 0, 0, 0, 0, 0 })).ToUInt64());

        Assert.True(((Span<byte>)Word).ToBool());

        Assert.False(((Span<byte>)(new byte[9])).ToBool());

        Assert.False(((Span<byte>)Array.Empty<byte>()).ToBool());
    }

    [Theory(DisplayName = "An Int32 And An Int64 Written By ToBytes Read Back, Negative Values Included.")]
    [InlineData(0L)]
    [InlineData(1L)]
    [InlineData(-1L)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    [InlineData(-123456789L)]
    public void NarrowRoundTrip(long Number)
    {
        // Arrange
        var Narrow = (int)Number;

        // Act
        var Four = Narrow.ToBytes();

        var Eight = Number.ToBytes();

        // Assert
        Assert.Equal(Narrow, ((Span<byte>)Four).ToInt32());

        Assert.Equal(Number, ((Span<byte>)Eight).ToInt64());

        Assert.Equal(Narrow, ((Span<byte>)(Narrow.ToBytes(IsBigEndian: false))).ToInt32(IsBigEndian: false));

        Assert.Equal(Number, ((Span<byte>)(Number.ToBytes(IsBigEndian: false))).ToInt64(IsBigEndian: false));
    }

    [Fact(DisplayName = "ToInt256 Returns An Int256: A Full Word By Its Sign, A Short One Zero-Extended, In Both Byte Orders.")]
    public void ToInt256ReturnsInt256()
    {
        // Arrange
        var Word = Convert.FromHexString("fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffe");

        var Reversed = Word.Reverse().ToArray();

        byte[] Short = [0xff];

        // Act
        var Value = ((Span<byte>)Word).ToInt256();

        var LittleEndian = ((Span<byte>)Reversed).ToInt256(IsBigEndian: false);

        var Zero = ((Span<byte>)Array.Empty<byte>()).ToInt256();

        BigInteger Declared = ((Span<byte>)Word).ToInt256();

        // Assert
        Assert.IsType<Int256>(Value);

        Assert.Equal((Int256)(-2), Value);

        Assert.Equal((Int256)(-2), LittleEndian);

        Assert.Equal((Int256)255, ((Span<byte>)Short).ToInt256());

        Assert.Equal(Int256.Zero, Zero);

        Assert.Equal(new BigInteger(-2), Declared);

        Assert.Throws<ArgumentException>(() => ((Span<byte>)new byte[33]).ToInt256());
    }
}
