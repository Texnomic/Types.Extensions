namespace Texnomic.Types.Extensions.Tests;

/// <summary>
/// Tests for the extension methods that decode bytes and hexadecimal text into 256-bit words.
/// </summary>
public sealed class WordDecodingTests
{
    /// <summary>The hash of the first Ethereum transaction, in block 46147.</summary>
    private const string TransactionHash = "5c504ed432cb51138bcf09aa5e8a410dd4a1e204ef84bfed1be16dfba1b22060";

    private static readonly BigInteger TransactionHashNumber = BigInteger.Parse($"0{TransactionHash}", NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    // ───────────────────────────── ToUInt256 ─────────────────────────────

    [Fact(DisplayName = "ToUInt256 Decodes A 32-Byte Word From An Array, A Span And A Read-Only Span.")]
    public void ToUInt256Receivers()
    {
        // Arrange
        var Bytes = Convert.FromHexString(TransactionHash);

        // Act
        UInt256 FromArray = Bytes.ToUInt256();

        UInt256 FromSpan = ((Span<byte>)Bytes).ToUInt256();

        UInt256 FromReadOnlySpan = ((ReadOnlySpan<byte>)Bytes).ToUInt256();

        // Assert
        Assert.Equal(TransactionHashNumber, FromArray.ToBigInteger());

        Assert.Equal(FromArray, FromSpan);

        Assert.Equal(FromArray, FromReadOnlySpan);
    }

    [Fact(DisplayName = "ToUInt256 Zero-Extends Input Shorter Than 32 Bytes.")]
    public void ToUInt256Short()
    {
        // Arrange
        byte[] Bytes = [0x01, 0x02];

        // Act
        var BigEndian = Bytes.ToUInt256();

        var LittleEndian = Bytes.ToUInt256(IsBigEndian: false);

        var Empty = Array.Empty<byte>().ToUInt256();

        // Assert
        Assert.Equal(new UInt256(0x0102), BigEndian);

        Assert.Equal(new UInt256(0x0201), LittleEndian);

        Assert.Equal(UInt256.Zero, Empty);
    }

    [Theory(DisplayName = "ToUInt256 Rejects Input Longer Than 32 Bytes In Either Byte Order.")]
    [InlineData(true)]
    [InlineData(false)]
    public void ToUInt256Long(bool IsBigEndian)
    {
        // Arrange: 33 zero bytes. The value would fit; the length is what is rejected.
        var Bytes = new byte[33];

        // Assert
        Assert.Throws<ArgumentException>(() => Bytes.ToUInt256(IsBigEndian));

        Assert.Throws<ArgumentException>(() => ((ReadOnlySpan<byte>)Bytes).ToUInt256(IsBigEndian));

        Assert.Throws<ArgumentException>(() => ((Span<byte>)Bytes).ToUInt256(IsBigEndian));
    }

    [Fact(DisplayName = "ToUInt256 Reads Little-Endian Bytes As The Reverse Of Big-Endian.")]
    public void ToUInt256LittleEndian()
    {
        // Arrange
        var BigEndian = Convert.FromHexString(TransactionHash);

        var LittleEndian = BigEndian.Reverse().ToArray();

        // Act
        var Value = LittleEndian.ToUInt256(IsBigEndian: false);

        // Assert
        Assert.Equal(TransactionHashNumber, Value.ToBigInteger());
    }

    [Fact(DisplayName = "ToBigInteger Decodes Unsigned Values Longer Than 32 Bytes.")]
    public void ToBigIntegerLong()
    {
        // Arrange: 40 bytes of 0xff, an unsigned value of 320 bits.
        var Bytes = Enumerable.Repeat((byte)0xff, 40).ToArray();

        var Expected = (BigInteger.One << 320) - 1;

        // Assert
        Assert.Equal(Expected, Bytes.ToBigInteger());

        Assert.Equal(Expected, ((ReadOnlySpan<byte>)Bytes).ToBigInteger());

        Assert.Equal(Expected, ((Span<byte>)Bytes).ToBigInteger());
    }

    // ───────────────────────────── ToUInt256Array ─────────────────────────────

    [Fact(DisplayName = "ToUInt256Array Decodes One Word Per 32 Bytes.")]
    public void ToUInt256ArrayWords()
    {
        // Arrange: the return data of an ERC-20 call with two words, 10^18 and the transaction hash.
        var Bytes = Convert.FromHexString($"{new string('0', 49)}de0b6b3a7640000{TransactionHash}");

        // Act
        UInt256[] FromArray = Bytes.ToUInt256Array();

        UInt256[] FromReadOnlySpan = ((ReadOnlySpan<byte>)Bytes).ToUInt256Array();

        UInt256[] FromSpan = ((Span<byte>)Bytes).ToUInt256Array();

        // Assert
        Assert.Equal([new UInt256(1_000_000_000_000_000_000), UInt256.FromBigInteger(TransactionHashNumber)], FromArray);

        Assert.Equal(FromArray, FromReadOnlySpan);

        Assert.Equal(FromArray, FromSpan);
    }

    [Fact(DisplayName = "ToUInt256Array Gives No Words For Empty Input.")]
    public void ToUInt256ArrayEmpty()
    {
        // Act
        var Words = Array.Empty<byte>().ToUInt256Array();

        // Assert
        Assert.Empty(Words);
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

        Assert.Throws<ArgumentException>(() => ((ReadOnlySpan<byte>)Bytes).ToUInt256Array());

        Assert.Throws<ArgumentException>(() => ((Span<byte>)Bytes).ToUInt256Array());
    }

    // ───────────────────────────── TakeWord ─────────────────────────────

    [Fact(DisplayName = "TakeWord Takes A Word Index, As SkipWord Takes A Word Count.")]
    public void TakeWordIndex()
    {
        // Arrange: three words whose bytes are all 1, all 2 and all 3.
        var Bytes = Enumerable.Range(0, 96).Select(Index => (byte)((Index / 32) + 1)).ToArray();

        ReadOnlySpan<byte> Data = Bytes;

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

    [Fact(DisplayName = "TakeWord On A Writable Span Uses The Same Word Index.")]
    public void TakeWordIndexSpan()
    {
        // Arrange
        var Bytes = Enumerable.Range(0, 64).Select(Index => (byte)((Index / 32) + 1)).ToArray();

        Span<byte> Data = Bytes;

        // Act
        var Second = Data.TakeWord(1).ToArray();

        // Assert
        Assert.Equal(Enumerable.Repeat((byte)2, 32), Second);
    }

    // ───────────────────────────── HexToUInt256 ─────────────────────────────

    [Theory(DisplayName = "HexToUInt256 Parses Prefixed Hexadecimal Of Any Length Up To 64 Digits.")]
    [InlineData("0x", "0")]
    [InlineData("0x0", "0")]
    [InlineData("0x1", "1")]
    [InlineData("0xabc", "abc")]
    [InlineData("0xABC", "abc")]
    [InlineData("0xde0b6b3a7640000", "de0b6b3a7640000")]
    [InlineData("0x00000000000000000000000000000000000000000000000000000000000000ff", "ff")]
    [InlineData("0x5c504ed432cb51138bcf09aa5e8a410dd4a1e204ef84bfed1be16dfba1b22060", TransactionHash)]
    [InlineData("0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    public void HexToUInt256Values(string Text, string Expected)
    {
        // Arrange
        var ExpectedNumber = BigInteger.Parse($"0{Expected}", NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        // Act
        UInt256 FromString = Text.HexToUInt256();

        UInt256 FromSpan = Text.AsSpan().HexToUInt256();

        // Assert
        Assert.Equal(ExpectedNumber, FromString.ToBigInteger());

        Assert.Equal(FromString, FromSpan);
    }

    [Fact(DisplayName = "HexToUInt256 Does Not Modify An Odd-Length Input String.")]
    public void HexToUInt256LeavesInput()
    {
        // Arrange: a string built at run time, so no literal is shared with another test.
        var Text = new string(['0', 'x', 'a', 'b', 'c']);

        // Act
        var Value = Text.HexToUInt256();

        // Assert
        Assert.Equal(new UInt256(0xabc), Value);

        Assert.Equal("0xabc", Text);
    }

    [Fact(DisplayName = "HexToBytes Aligns An Odd-Length Input In Place, By Design.")]
    public void HexToBytesAlignsInPlace()
    {
        // Arrange: this pins deliberate behaviour. HexToBytes pads an odd-length payload by
        // overwriting the 'x' of the prefix with '0' in the caller's memory, to avoid an
        // allocation. It is intentional and recorded in docs/decisions/0002-uint256-helpers.md;
        // it is not a bug to fix.
        var Text = new string(['0', 'x', 'a', 'b', 'c']);

        // Act
        var Bytes = Text.HexToBytes();

        // Assert
        Assert.Equal([0x0a, 0xbc], Bytes);

        Assert.Equal("00abc", Text);
    }

    [Fact(DisplayName = "HexToUInt256 Rejects More Than 64 Digits.")]
    public void HexToUInt256Long()
    {
        // Arrange: 65 digits, a leading zero included.
        var Text = $"0x0{new string('f', 64)}";

        // Assert
        Assert.Throws<ArgumentException>(() => Text.HexToUInt256());
    }

    [Theory(DisplayName = "HexToUInt256 Rejects A Character That Is Not A Hexadecimal Digit.")]
    [InlineData("0xg")]
    [InlineData("0x12 34")]
    [InlineData("0x-1")]
    public void HexToUInt256Malformed(string Text)
    {
        // Assert
        Assert.Throws<FormatException>(() => Text.HexToUInt256());
    }

    [Fact(DisplayName = "HexToBigDecimal Still Accepts Values Wider Than 256 Bits.")]
    public void HexToBigDecimalWide()
    {
        // Arrange: 66 digits, 264 bits.
        var Text = $"0x{new string('f', 66)}";

        var Expected = (BigInteger.One << 264) - 1;

        // Act
        var Value = Text.HexToBigDecimal();

        // Assert
        Assert.Equal(new BigDecimal(Expected), Value);
    }

    // ───────────────────────────── BigInteger.AsHex ─────────────────────────────

    [Theory(DisplayName = "BigInteger AsHex Writes Zero As A Single Zero Digit.")]
    [InlineData("0", true, "0x0")]
    [InlineData("0", false, "0")]
    [InlineData("1", true, "0x1")]
    [InlineData("255", true, "0xff")]
    [InlineData("255", false, "ff")]
    [InlineData("1000000000000000000", true, "0xde0b6b3a7640000")]
    public void BigIntegerAsHex(string Number, bool Prefixed, string Expected)
    {
        // Arrange
        var Value = BigInteger.Parse(Number, CultureInfo.InvariantCulture);

        // Act
        var Hex = Value.AsHex(Prefixed);

        // Assert
        Assert.Equal(Expected, Hex);
    }

    // ───────────────────────────── Signed and narrowing decoders ─────────────────────────────
    //
    // The tests below pin behaviour that is known to be inconsistent and is left unchanged on
    // purpose, because current callers depend on both forms. See the open question in
    // docs/decisions/0002-uint256-helpers.md before changing any of it.

    [Fact(DisplayName = "Pinned: ToInt256 Takes The Sign At The Input's Own Length.")]
    public void ToInt256InputLengthSign()
    {
        // Arrange: one byte 0xff is -1 as an 8-bit number and 255 as a 256-bit word.
        byte[] Bytes = [0xff];

        // Assert
        Assert.Equal(BigInteger.MinusOne, Bytes.ToInt256());

        Assert.Equal(BigInteger.MinusOne, ((ReadOnlySpan<byte>)Bytes).ToInt256());

        Assert.Equal(new UInt256(255), Bytes.ToUInt256());
    }

    [Fact(DisplayName = "Pinned: ToInt32 Is Unsigned On Arrays And Signed On Spans.")]
    public void ToInt32ArrayVersusSpan()
    {
        // Arrange
        byte[] Short = [0xff];

        var Word = Enumerable.Repeat((byte)0xff, 32).ToArray();

        // Assert
        Assert.Equal(255, Short.ToInt32());

        Assert.Equal(-1, ((ReadOnlySpan<byte>)Short).ToInt32());

        Assert.Equal(-1, ((ReadOnlySpan<byte>)Word).ToInt32());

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

        Assert.Throws<OverflowException>(() => ((ReadOnlySpan<byte>)Bytes).ToUInt32());

        Assert.True(Bytes.ToBool());
    }
}
