namespace Texnomic.Types.Extensions.Tests;

/// <summary>The helpers that decode a signed 256-bit word return <see cref="Int256"/>.</summary>
public sealed class Int256HelperTests
{
    private const string MinusTwo = "fffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffe";

    [Fact(DisplayName = "ToInt256 Returns An Int256 From All Three Byte Receivers In Both Byte Orders.")]
    public void ToInt256()
    {
        // Arrange
        var Bytes = Convert.FromHexString(MinusTwo);

        var Reversed = Bytes.Reverse().ToArray();

        // Act
        var FromArray = Bytes.ToInt256();

        var FromReadOnlySpan = ((ReadOnlySpan<byte>)Bytes).ToInt256();

        var FromSpan = ((Span<byte>)Bytes).ToInt256();

        var FromLittleEndian = Reversed.ToInt256(IsBigEndian: false);

        // Assert
        Assert.IsType<Int256>(FromArray);

        Assert.Equal((Int256)(-2), FromArray);

        Assert.Equal((Int256)(-2), FromReadOnlySpan);

        Assert.Equal((Int256)(-2), FromSpan);

        Assert.Equal((Int256)(-2), FromLittleEndian);
    }

    [Fact(DisplayName = "ToInt256 Zero-Extends Short Input And Rejects More Than 32 Bytes.")]
    public void ToInt256Lengths()
    {
        // Arrange
        byte[] One = [0xff];

        // Assert
        Assert.Equal((Int256)255, One.ToInt256());

        Assert.Equal(Int256.Zero, Array.Empty<byte>().ToInt256());

        Assert.Throws<ArgumentException>(() => new byte[33].ToInt256());
    }

    [Fact(DisplayName = "HexToInt256 And GetHexInt256 Return An Int256.")]
    public void HexHelpers()
    {
        // Arrange
        var Text = new string($"0x{MinusTwo}".AsSpan());

        var Reader = new Utf8JsonReader(Encoding.UTF8.GetBytes($"\"0x{MinusTwo}\""));

        Reader.Read();

        // Act
        var FromString = Text.HexToInt256();

        var FromSpan = new string($"0x{MinusTwo}".AsSpan()).AsSpan().HexToInt256();

        var FromReader = Reader.GetHexInt256();

        // Assert
        Assert.IsType<Int256>(FromString);

        Assert.Equal((Int256)(-2), FromString);

        Assert.Equal((Int256)(-2), FromSpan);

        Assert.Equal((Int256)(-2), FromReader);
    }

    [Fact(DisplayName = "A Declaration Typed BigInteger Still Compiles And Keeps The Value.")]
    public void ImplicitBigInteger()
    {
        // Arrange
        var Bytes = Convert.FromHexString(MinusTwo);

        // Act
        BigInteger Value = Bytes.ToInt256();

        // Assert
        Assert.Equal(new BigInteger(-2), Value);
    }

    [Fact(DisplayName = "The BigInteger Writers And The New Type Agree Byte For Byte.")]
    public void WritersAgree()
    {
        // Arrange
        var Random = new Random(4101);

        for (var Iteration = 0; Iteration < 2000; Iteration++)
        {
            var Source = new byte[Random.Next(1, 33)];

            Random.NextBytes(Source);

            var Number = new BigInteger(Source, isUnsigned: false, isBigEndian: true);

            var Word = Int256.FromBigInteger(Number);

            // Assert
            Assert.Equal(Word.ToBytes(), Number.ToInt256Bytes());

            Assert.Equal(Word.ToBytes().Reverse(), Number.ToInt256Bytes(IsBigEndian: false));

            Assert.Equal(Word.AsHex(), Number.AsInt256Hex());

            Assert.Equal(Word, Number.ToInt256Bytes().ToInt256());
        }
    }
}
