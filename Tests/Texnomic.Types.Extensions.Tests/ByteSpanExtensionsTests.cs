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

    [Fact(DisplayName = "Pinned: ToInt32 On A Span Reads The Bytes As Signed At Their Own Length.")]
    public void ToInt32Signed()
    {
        // Arrange: left unchanged on purpose; see docs/decisions/0002-uint256-helpers.md.
        Span<byte> Short = [0xff];

        // Assert
        Assert.Equal(-1, Short.ToInt32());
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
