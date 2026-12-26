namespace Texnomic.Types.Extensions.Tests;

public sealed class ByteReadOnlySpanExtensionsTests
{
    [Fact(DisplayName = "ToUInt256 Decodes A 32-Byte Read-Only Span As One Word.")]
    public void ToUInt256Word()
    {
        // Arrange
        ReadOnlySpan<byte> Bytes = WordSamples.TransactionHashBytes;

        // Act
        UInt256 Value = Bytes.ToUInt256();

        // Assert
        Assert.Equal(WordSamples.TransactionHashNumber, Value.ToBigInteger());
    }

    [Fact(DisplayName = "ToUInt256 Zero-Extends A Short Read-Only Span In Either Byte Order.")]
    public void ToUInt256Short()
    {
        // Arrange
        ReadOnlySpan<byte> Bytes = [0x01, 0x02];

        // Assert
        Assert.Equal(new UInt256(0x0102), Bytes.ToUInt256());

        Assert.Equal(new UInt256(0x0201), Bytes.ToUInt256(IsBigEndian: false));
    }

    [Theory(DisplayName = "ToUInt256 Rejects A Read-Only Span Longer Than 32 Bytes In Either Byte Order.")]
    [InlineData(true)]
    [InlineData(false)]
    public void ToUInt256Long(bool IsBigEndian)
    {
        // Arrange
        var Bytes = new byte[33];

        // Assert
        Assert.Throws<ArgumentException>(() => ((ReadOnlySpan<byte>)Bytes).ToUInt256(IsBigEndian));
    }

    [Fact(DisplayName = "ToBigInteger Decodes An Unsigned Read-Only Span Longer Than 32 Bytes.")]
    public void ToBigIntegerLong()
    {
        // Arrange
        ReadOnlySpan<byte> Bytes = Enumerable.Repeat((byte)0xff, 40).ToArray();

        // Assert
        Assert.Equal((BigInteger.One << 320) - 1, Bytes.ToBigInteger());
    }

    [Fact(DisplayName = "ToUInt256Array Decodes One Word Per 32 Bytes Of A Read-Only Span.")]
    public void ToUInt256ArrayWords()
    {
        // Arrange
        ReadOnlySpan<byte> Bytes = WordSamples.TwoWords;

        // Act
        UInt256[] Words = Bytes.ToUInt256Array();

        // Assert
        Assert.Equal(WordSamples.TwoWordsExpected, Words);
    }

    [Fact(DisplayName = "ToUInt256Array Reads Each Word Of A Read-Only Span Little-Endian When Asked.")]
    public void ToUInt256ArrayLittleEndian()
    {
        // Arrange
        var Bytes = WordSamples.TwoWords;

        Array.Reverse(Bytes, 0, 32);

        Array.Reverse(Bytes, 32, 32);

        // Act
        var Words = ((ReadOnlySpan<byte>)Bytes).ToUInt256Array(IsBigEndian: false);

        // Assert
        Assert.Equal(WordSamples.TwoWordsExpected, Words);
    }

    [Theory(DisplayName = "ToUInt256Array Rejects A Read-Only Span With A Trailing Partial Word.")]
    [InlineData(1)]
    [InlineData(33)]
    [InlineData(63)]
    public void ToUInt256ArrayPartialWord(int Length)
    {
        // Arrange
        var Bytes = new byte[Length];

        // Assert
        Assert.Throws<ArgumentException>(() => ((ReadOnlySpan<byte>)Bytes).ToUInt256Array());
    }

    [Fact(DisplayName = "TakeWord Takes A Word Index, As SkipWord Takes A Word Count.")]
    public void TakeWordIndex()
    {
        // Arrange: three words whose bytes are all 1, all 2 and all 3.
        ReadOnlySpan<byte> Data = Enumerable.Range(0, 96).Select(Index => (byte)((Index / 32) + 1)).ToArray();

        // Act
        var First = Data.TakeWord().ToArray();

        var Second = Data.TakeWord(1).ToArray();

        var Third = Data.TakeWord(2).ToArray();

        var Skipped = Data.SkipWord(2).TakeWord().ToArray();

        // Assert
        Assert.Equal(Enumerable.Repeat((byte)1, 32), First);

        Assert.Equal(Enumerable.Repeat((byte)2, 32), Second);

        Assert.Equal(Enumerable.Repeat((byte)3, 32), Third);

        Assert.Equal(Third, Skipped);
    }

    [Fact(DisplayName = "Pinned: ToInt32 On A Read-Only Span Reads The Bytes As Signed At Their Own Length.")]
    public void ToInt32Signed()
    {
        // Arrange: left unchanged on purpose; see docs/decisions/0002-uint256-helpers.md.
        ReadOnlySpan<byte> Short = [0xff];

        ReadOnlySpan<byte> Word = Enumerable.Repeat((byte)0xff, 32).ToArray();

        // Assert
        Assert.Equal(-1, Short.ToInt32());

        Assert.Equal(-1, Word.ToInt32());
    }

    [Fact(DisplayName = "ToUInt32 On A Read-Only Span Throws Instead Of Truncating.")]
    public void NarrowingThrows()
    {
        // Arrange: 2^32.
        var Bytes = new byte[] { 0x01, 0, 0, 0, 0 };

        // Assert
        Assert.Throws<OverflowException>(() => ((ReadOnlySpan<byte>)Bytes).ToUInt32());
    }

    [Theory(DisplayName = "ToInt256 Takes The Sign From Bit 255 Of The Full Word Of A Read-Only Span.")]
    [InlineData("ff", "255")]
    [InlineData("80", "128")]
    [InlineData("7fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "57896044618658097711785492504343953926634992332820282019728792003956564819967")]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", "-57896044618658097711785492504343953926634992332820282019728792003956564819968")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "-1")]
    [InlineData("fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff9", "-7")]
    public void ToInt256FullWidth(string Hex, string Expected)
    {
        // Arrange: a short input is zero-extended, so one byte 0xff is 255 and not -1.
        ReadOnlySpan<byte> Bytes = Convert.FromHexString(Hex);

        // Act
        var Value = Bytes.ToInt256();

        // Assert
        Assert.Equal(BigInteger.Parse(Expected, CultureInfo.InvariantCulture), Value);
    }

    [Fact(DisplayName = "ToInt256 Rejects More Than 32 Bytes Of A Read-Only Span.")]
    public void ToInt256Long()
    {
        // Arrange
        var Bytes = new byte[33];

        // Assert
        Assert.Throws<ArgumentException>(() => ((ReadOnlySpan<byte>)Bytes).ToInt256());
    }

    [Fact(DisplayName = "ToInt256 Returns An Int256: A Full Word By Its Sign, A Short One Zero-Extended, In Both Byte Orders.")]
    public void ToInt256ReturnsInt256()
    {
        // Arrange
        var Word = Convert.FromHexString("fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffe");

        var Reversed = Word.Reverse().ToArray();

        byte[] Short = [0xff];

        // Act
        var Value = ((ReadOnlySpan<byte>)Word).ToInt256();

        var LittleEndian = ((ReadOnlySpan<byte>)Reversed).ToInt256(IsBigEndian: false);

        var Zero = ((ReadOnlySpan<byte>)Array.Empty<byte>()).ToInt256();

        BigInteger Declared = ((ReadOnlySpan<byte>)Word).ToInt256();

        // Assert
        Assert.IsType<Int256>(Value);

        Assert.Equal((Int256)(-2), Value);

        Assert.Equal((Int256)(-2), LittleEndian);

        Assert.Equal((Int256)255, ((ReadOnlySpan<byte>)Short).ToInt256());

        Assert.Equal(Int256.Zero, Zero);

        Assert.Equal(new BigInteger(-2), Declared);

        Assert.Throws<ArgumentException>(() => ((ReadOnlySpan<byte>)new byte[33]).ToInt256());
    }
}
