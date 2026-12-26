namespace Texnomic.Types.Extensions.Tests;

public sealed class ByteArrayExtensionsTests
{
    [Fact(DisplayName = "ToUInt256 Decodes A 32-Byte Array As One Word.")]
    public void ToUInt256Word()
    {
        // Arrange
        var Bytes = WordSamples.TransactionHashBytes;

        // Act
        UInt256 Value = Bytes.ToUInt256();

        // Assert
        Assert.Equal(WordSamples.TransactionHashNumber, Value.ToBigInteger());
    }

    [Fact(DisplayName = "ToUInt256 Zero-Extends An Array Shorter Than 32 Bytes.")]
    public void ToUInt256Short()
    {
        // Arrange
        byte[] Bytes = [0x01, 0x02];

        // Assert
        Assert.Equal(new UInt256(0x0102), Bytes.ToUInt256());

        Assert.Equal(new UInt256(0x0201), Bytes.ToUInt256(IsBigEndian: false));

        Assert.Equal(UInt256.Zero, Array.Empty<byte>().ToUInt256());
    }

    [Fact(DisplayName = "ToUInt256 Reads A Little-Endian Array As The Reverse Of Big-Endian.")]
    public void ToUInt256LittleEndian()
    {
        // Arrange
        var LittleEndian = WordSamples.TransactionHashBytes.Reverse().ToArray();

        // Act
        var Value = LittleEndian.ToUInt256(IsBigEndian: false);

        // Assert
        Assert.Equal(WordSamples.TransactionHashNumber, Value.ToBigInteger());
    }

    [Theory(DisplayName = "ToUInt256 Rejects An Array Longer Than 32 Bytes In Either Byte Order.")]
    [InlineData(true)]
    [InlineData(false)]
    public void ToUInt256Long(bool IsBigEndian)
    {
        // Arrange: 33 zero bytes. The value would fit; the length is what is rejected.
        var Bytes = new byte[33];

        // Assert
        Assert.Throws<ArgumentException>(() => Bytes.ToUInt256(IsBigEndian));
    }

    [Fact(DisplayName = "ToBigInteger Decodes An Unsigned Array Longer Than 32 Bytes.")]
    public void ToBigIntegerLong()
    {
        // Arrange: 40 bytes of 0xff, an unsigned value of 320 bits.
        var Bytes = Enumerable.Repeat((byte)0xff, 40).ToArray();

        // Assert
        Assert.Equal((BigInteger.One << 320) - 1, Bytes.ToBigInteger());
    }

    [Fact(DisplayName = "ToUInt256Array Decodes One Word Per 32 Bytes.")]
    public void ToUInt256ArrayWords()
    {
        // Act
        UInt256[] Words = WordSamples.TwoWords.ToUInt256Array();

        // Assert
        Assert.Equal(WordSamples.TwoWordsExpected, Words);
    }

    [Fact(DisplayName = "ToUInt256Array Reads Each Word Little-Endian When Asked.")]
    public void ToUInt256ArrayLittleEndian()
    {
        // Arrange: each word reversed in place, the words themselves in the same order.
        var Bytes = WordSamples.TwoWords;

        Array.Reverse(Bytes, 0, 32);

        Array.Reverse(Bytes, 32, 32);

        // Act
        var Words = Bytes.ToUInt256Array(IsBigEndian: false);

        // Assert
        Assert.Equal(WordSamples.TwoWordsExpected, Words);
    }

    [Fact(DisplayName = "ToUInt256Array Gives No Words For An Empty Array.")]
    public void ToUInt256ArrayEmpty()
    {
        // Assert
        Assert.Empty(Array.Empty<byte>().ToUInt256Array());
    }

    [Theory(DisplayName = "ToUInt256Array Rejects A Trailing Partial Word.")]
    [InlineData(1)]
    [InlineData(31)]
    [InlineData(33)]
    [InlineData(63)]
    public void ToUInt256ArrayPartialWord(int Length)
    {
        // Arrange
        var Bytes = new byte[Length];

        // Assert
        Assert.Throws<ArgumentException>(() => Bytes.ToUInt256Array());
    }

    [Fact(DisplayName = "Pinned: ToInt32 On An Array Reads The Bytes As Unsigned.")]
    public void ToInt32Unsigned()
    {
        // Arrange: left unchanged on purpose; see docs/decisions/0002-uint256-helpers.md.
        byte[] Short = [0xff];

        var Word = Enumerable.Repeat((byte)0xff, 32).ToArray();

        // Assert
        Assert.Equal(255, Short.ToInt32());

        Assert.Throws<OverflowException>(() => Word.ToInt32());
    }

    [Fact(DisplayName = "Narrowing Decoders Throw Instead Of Truncating.")]
    public void NarrowingThrows()
    {
        // Arrange: 2^64, one more than fits in 64 bits.
        byte[] Bytes = [0x01, 0, 0, 0, 0, 0, 0, 0, 0];

        // Assert
        Assert.Throws<OverflowException>(() => Bytes.ToUInt64());

        Assert.Throws<OverflowException>(() => Bytes.ToUInt32());
    }

    [Fact(DisplayName = "ToBool Is True For Any Non-Zero Value Of Any Length.")]
    public void ToBoolNonZero()
    {
        // Arrange
        byte[] Wide = [0x01, 0, 0, 0, 0, 0, 0, 0, 0];

        // Assert
        Assert.True(Wide.ToBool());

        Assert.False(new byte[9].ToBool());
    }

    [Theory(DisplayName = "ToInt256 Takes The Sign From Bit 255 Of The Full Word.")]
    [InlineData("ff", "255")]
    [InlineData("80", "128")]
    [InlineData("7fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "57896044618658097711785492504343953926634992332820282019728792003956564819967")]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", "-57896044618658097711785492504343953926634992332820282019728792003956564819968")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "-1")]
    [InlineData("fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff9", "-7")]
    public void ToInt256FullWidth(string Hex, string Expected)
    {
        // Arrange: a short input is zero-extended, so one byte 0xff is 255 and not -1.
        byte[] Bytes = Convert.FromHexString(Hex);

        // Act
        var Value = Bytes.ToInt256();

        // Assert
        Assert.Equal(BigInteger.Parse(Expected, CultureInfo.InvariantCulture), Value);
    }

    [Fact(DisplayName = "ToInt256 Rejects More Than 32 Bytes.")]
    public void ToInt256Long()
    {
        // Arrange
        var Bytes = new byte[33];

        // Assert
        Assert.Throws<ArgumentException>(() => ((byte[])Bytes).ToInt256());
    }

    [Fact(DisplayName = "Pinned: ToInt64 On An Array Reads The Bytes As Signed At Their Own Length.")]
    public void ToInt64Signed()
    {
        // Arrange: left unchanged on purpose; see docs/decisions/0002-uint256-helpers.md.
        byte[] Short = [0xff];

        // Assert
        Assert.Equal(-1L, Short.ToInt64());
    }

    [Fact(DisplayName = "ToInt256 Returns An Int256: A Full Word By Its Sign, A Short One Zero-Extended, In Both Byte Orders.")]
    public void ToInt256ReturnsInt256()
    {
        // Arrange
        var Word = Convert.FromHexString("fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffe");

        var Reversed = Word.Reverse().ToArray();

        byte[] Short = [0xff];

        // Act
        var Value = Word.ToInt256();

        var LittleEndian = Reversed.ToInt256(IsBigEndian: false);

        var Zero = Array.Empty<byte>().ToInt256();

        BigInteger Declared = Word.ToInt256();

        // Assert
        Assert.IsType<Int256>(Value);

        Assert.Equal((Int256)(-2), Value);

        Assert.Equal((Int256)(-2), LittleEndian);

        Assert.Equal((Int256)255, Short.ToInt256());

        Assert.Equal(Int256.Zero, Zero);

        Assert.Equal(new BigInteger(-2), Declared);

        Assert.Throws<ArgumentException>(() => new byte[33].ToInt256());
    }
}
