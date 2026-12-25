namespace Texnomic.Types.Extensions.Tests;

public sealed partial class UInt256Tests
{
    // ───────────────────────────── Formatting ─────────────────────────────

    [Theory(DisplayName = "ToString Is Prefixed Lowercase Hexadecimal Without Leading Zeros.")]
    [InlineData("0", "0x0")]
    [InlineData("1", "0x1")]
    [InlineData("ff", "0xff")]
    [InlineData("de0b6b3a7640000", "0xde0b6b3a7640000")]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    public void ToStringQuantity(string Value, string Expected)
    {
        // Act
        var Text = Word(Value).ToString();

        // Assert
        Assert.Equal(Expected, Text);
    }

    [Theory(DisplayName = "Format Strings Give Decimal, Hexadecimal And Binary Digits.")]
    [InlineData("ff", "D", "255")]
    [InlineData("10000000000000000", "D", "18446744073709551616")]
    [InlineData("ff", "x", "ff")]
    [InlineData("ff", "X", "FF")]
    [InlineData("ff", "X4", "00FF")]
    [InlineData("0", "x", "0")]
    [InlineData("80", "x", "80")]
    [InlineData("5", "b", "101")]
    [InlineData("5", "B8", "00000101")]
    [InlineData("ff", "", "0xff")]
    [InlineData("ff", null, "0xff")]
    public void ToStringFormats(string Value, string Format, string Expected)
    {
        // Act
        var Text = Word(Value).ToString(Format, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(Expected, Text);
    }

    [Fact(DisplayName = "The Largest Value Formats As 78 Decimal Digits.")]
    public void ToStringDecimalMaximum()
    {
        // Act
        var Text = UInt256.MaxValue.ToString("D", CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal("115792089237316195423570985008687907853269984665640564039457584007913129639935", Text);
    }

    [Fact(DisplayName = "TryFormat Writes Into A Span And Fails When It Is Too Short.")]
    public void TryFormatSpan()
    {
        // Arrange
        Span<char> Roomy = stackalloc char[8];

        Span<char> Tight = stackalloc char[3];

        var Value = new UInt256(255);

        // Act
        var Fits = Value.TryFormat(Roomy, out var Written, "X4", CultureInfo.InvariantCulture);

        var Overflows = Value.TryFormat(Tight, out var NotWritten, "X4", CultureInfo.InvariantCulture);

        // Assert
        Assert.True(Fits);

        Assert.Equal("00FF", Roomy[..Written].ToString());

        Assert.False(Overflows);

        Assert.Equal(0, NotWritten);
    }

    [Fact(DisplayName = "String Interpolation Uses The Format Specifier.")]
    public void InterpolationFormats()
    {
        // Arrange
        var Value = new UInt256(48879);

        // Act
        var Text = string.Create(CultureInfo.InvariantCulture, $"{Value} {Value:D} {Value:X}");

        // Assert
        Assert.Equal("0xbeef 48879 BEEF", Text);
    }

    // ───────────────────────────── Parsing ─────────────────────────────

    [Theory(DisplayName = "Parse Reads Decimal Text.")]
    [InlineData("0", "0")]
    [InlineData("1000000000000000000", "de0b6b3a7640000")]
    [InlineData("18446744073709551616", "10000000000000000")]
    [InlineData("115792089237316195423570985008687907853269984665640564039457584007913129639935", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    public void ParseDecimal(string Text, string Expected)
    {
        // Act
        var Value = UInt256.Parse(Text, CultureInfo.InvariantCulture);

        var Tried = UInt256.TryParse(Text, CultureInfo.InvariantCulture, out var TriedValue);

        // Assert
        Assert.Equal(Word(Expected), Value);

        Assert.True(Tried);

        Assert.Equal(Value, TriedValue);
    }

    [Theory(DisplayName = "Parse Reads Hexadecimal As Unsigned, With Or Without A Prefix.")]
    [InlineData("ff", "ff")]
    [InlineData("FF", "ff")]
    [InlineData("0xff", "ff")]
    [InlineData("0X80", "80")]
    [InlineData("8000000000000000", "8000000000000000")]
    [InlineData("0xffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", "ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff")]
    [InlineData("  0x2a  ", "2a")]
    public void ParseHexadecimal(string Text, string Expected)
    {
        // Act
        var Value = UInt256.Parse(Text, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        var FromSpan = UInt256.Parse(Text.AsSpan(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(Word(Expected), Value);

        Assert.Equal(Value, FromSpan);
    }

    [Theory(DisplayName = "ToString Output Parses Back To The Same Value.")]
    [MemberData(nameof(Edges))]
    public void ToStringRoundTrip(string Value)
    {
        // Arrange
        var Original = Word(Value);

        // Act
        var Back = UInt256.Parse(Original.ToString(), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(Original, Back);
    }

    [Theory(DisplayName = "The Default Parse Reads Back What ToString Writes.")]
    [MemberData(nameof(Edges))]
    public void DefaultParseRoundTrip(string Value)
    {
        // Arrange
        var Original = Word(Value);

        var Text = Original.ToString();

        // Act
        var Parsed = UInt256.Parse(Text, CultureInfo.InvariantCulture);

        var FromSpan = UInt256.Parse(Text.AsSpan(), CultureInfo.InvariantCulture);

        var Tried = UInt256.TryParse(Text, CultureInfo.InvariantCulture, out var TriedValue);

        var TriedSpan = UInt256.TryParse(Text.AsSpan(), CultureInfo.InvariantCulture, out var TriedSpanValue);

        // Assert
        Assert.Equal(Original, Parsed);

        Assert.Equal(Original, FromSpan);

        Assert.True(Tried);

        Assert.Equal(Original, TriedValue);

        Assert.True(TriedSpan);

        Assert.Equal(Original, TriedSpanValue);
    }

    [Theory(DisplayName = "The Default Parse Tells Hexadecimal From Decimal By The Prefix.")]
    [InlineData("255", "ff")]
    [InlineData("0xff", "ff")]
    [InlineData("0XFF", "ff")]
    [InlineData("  0x2a  ", "2a")]
    [InlineData("10", "a")]
    [InlineData("0x10", "10")]
    [InlineData("0", "0")]
    public void DefaultParsePrefix(string Text, string Expected)
    {
        // Act
        var Value = UInt256.Parse(Text, CultureInfo.InvariantCulture);

        // Assert
        Assert.Equal(Word(Expected), Value);
    }

    [Theory(DisplayName = "The Default Parse Rejects A Bare Prefix And Unprefixed Hexadecimal.")]
    [InlineData("0x")]
    [InlineData("ff")]
    [InlineData("0xgg")]
    public void DefaultParseMalformed(string Text)
    {
        // Assert
        Assert.Throws<FormatException>(() => UInt256.Parse(Text, CultureInfo.InvariantCulture));

        Assert.False(UInt256.TryParse(Text, CultureInfo.InvariantCulture, out _));
    }

    [Theory(DisplayName = "Parse Rejects Values Outside The Range With An Overflow.")]
    [InlineData("-1")]
    [InlineData("115792089237316195423570985008687907853269984665640564039457584007913129639936")]
    public void ParseOverflow(string Text)
    {
        // Act
        var Tried = UInt256.TryParse(Text, CultureInfo.InvariantCulture, out var Value);

        // Assert
        Assert.Throws<OverflowException>(() => UInt256.Parse(Text, CultureInfo.InvariantCulture));

        Assert.False(Tried);

        Assert.Equal(UInt256.Zero, Value);
    }

    [Fact(DisplayName = "Parse Rejects 65 Hexadecimal Digits With An Overflow.")]
    public void ParseHexadecimalOverflow()
    {
        // Arrange
        var Text = $"1{new string('0', 64)}";

        // Assert
        Assert.Throws<OverflowException>(() => UInt256.Parse(Text, NumberStyles.HexNumber, CultureInfo.InvariantCulture));

        Assert.False(UInt256.TryParse(Text, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _));
    }

    [Theory(DisplayName = "Parse Rejects Text That Is Not A Number.")]
    [InlineData("", NumberStyles.Integer)]
    [InlineData("0x", NumberStyles.HexNumber)]
    [InlineData("0xzz", NumberStyles.HexNumber)]
    [InlineData("0xff", NumberStyles.Integer)]
    [InlineData("12 34", NumberStyles.Integer)]
    [InlineData(" ff", NumberStyles.AllowHexSpecifier)]
    public void ParseMalformed(string Text, NumberStyles Style)
    {
        // Assert
        Assert.Throws<FormatException>(() => UInt256.Parse(Text, Style, CultureInfo.InvariantCulture));

        Assert.False(UInt256.TryParse(Text, Style, CultureInfo.InvariantCulture, out _));
    }

    [Fact(DisplayName = "Parse Throws On Null And TryParse Returns False.")]
    public void ParseNull()
    {
        // Assert
        Assert.Throws<ArgumentNullException>(() => UInt256.Parse(null, CultureInfo.InvariantCulture));

        Assert.False(UInt256.TryParse(null, CultureInfo.InvariantCulture, out _));
    }

    // ───────────────────────────── Binary integer ─────────────────────────────

    [Theory(DisplayName = "Bit Counts Match The Binary Representation.")]
    [MemberData(nameof(Edges))]
    public void BitCounts(string Value)
    {
        // Arrange
        var Bits = Number(Value).ToString("B", CultureInfo.InvariantCulture).TrimStart('0').PadLeft(256, '0');

        var ExpectedPopCount = Bits.Count(Bit => Bit is '1');

        var ExpectedLeading = Bits.Contains('1') ? Bits.IndexOf('1', StringComparison.Ordinal) : 256;

        var ExpectedTrailing = Bits.Contains('1') ? 255 - Bits.LastIndexOf('1') : 256;

        // Act
        var PopCount = UInt256.PopCount(Word(Value));

        var Leading = UInt256.LeadingZeroCount(Word(Value));

        var Trailing = UInt256.TrailingZeroCount(Word(Value));

        var BitLength = Word(Value).GetShortestBitLength();

        // Assert
        Assert.Equal(new UInt256((ulong)ExpectedPopCount), PopCount);

        Assert.Equal(new UInt256((ulong)ExpectedLeading), Leading);

        Assert.Equal(new UInt256((ulong)ExpectedTrailing), Trailing);

        Assert.Equal(256 - ExpectedLeading, BitLength);
    }

    [Theory(DisplayName = "IsPow2 And Log2 Agree With The Highest Set Bit.")]
    [InlineData("1", true, 0)]
    [InlineData("2", true, 1)]
    [InlineData("3", false, 1)]
    [InlineData("ffffffffffffffff", false, 63)]
    [InlineData("10000000000000000", true, 64)]
    [InlineData("100000000000000000000000000000000", true, 128)]
    [InlineData("8000000000000000000000000000000000000000000000000000000000000000", true, 255)]
    [InlineData("ffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffffff", false, 255)]
    [InlineData("0", false, 0)]
    public void PowersOfTwo(string Value, bool IsPower, ulong Logarithm)
    {
        // Assert
        Assert.Equal(IsPower, UInt256.IsPow2(Word(Value)));

        Assert.Equal(new UInt256(Logarithm), UInt256.Log2(Word(Value)));
    }

    [Fact(DisplayName = "Parity Follows The Lowest Bit.")]
    public void Parity()
    {
        // Arrange
        var Even = Word(SignBit);

        var Odd = UInt256.MaxValue;

        // Assert
        Assert.True(UInt256.IsEvenInteger(Even));

        Assert.False(UInt256.IsOddInteger(Even));

        Assert.True(UInt256.IsOddInteger(Odd));

        Assert.False(UInt256.IsEvenInteger(Odd));

        Assert.Equal(32, Odd.GetByteCount());
    }

    // ───────────────────────────── Generic math ─────────────────────────────

    [Fact(DisplayName = "Generic Math Code Runs Over UInt256.")]
    public void GenericAlgorithm()
    {
        // Arrange: 20! = 2432902008176640000 still fits 64 bits; 30! needs 108.
        var Expected = BigInteger.Parse("265252859812191058636308480000000", CultureInfo.InvariantCulture);

        // Act
        var Factorial = Factorial<UInt256>(30);

        // Assert
        Assert.Equal(Expected, Factorial.ToBigInteger());
    }

    [Fact(DisplayName = "Generic Identities And Limits Are Those Of An Unsigned 256-Bit Integer.")]
    public void GenericConstants()
    {
        // Assert
        Assert.Equal(UInt256.Zero, Identity<UInt256>.Additive);

        Assert.Equal(UInt256.One, Identity<UInt256>.Multiplicative);

        Assert.Equal(UInt256.MaxValue, Identity<UInt256>.Largest);

        Assert.Equal(UInt256.Zero, Identity<UInt256>.Smallest);

        Assert.Equal(UInt256.MaxValue, Identity<UInt256>.AllBits);
    }

    [Fact(DisplayName = "Checked Creation Converts In Range And Throws Out Of Range.")]
    public void CreateChecked()
    {
        // Assert
        Assert.Equal(new UInt256(ulong.MaxValue), WordChecked(ulong.MaxValue));

        Assert.Equal(Word(Modulus - 1), WordChecked(Modulus - 1));

        Assert.Equal(42, int.CreateChecked(new UInt256(42)));

        Assert.Equal(Modulus - 1, BigInteger.CreateChecked(UInt256.MaxValue));

        Assert.Throws<OverflowException>(() => WordChecked(-1));

        Assert.Throws<OverflowException>(() => WordChecked(Modulus));

        Assert.Throws<OverflowException>(() => ulong.CreateChecked(UInt256.MaxValue));
    }

    [Fact(DisplayName = "Saturating Creation Clamps To The Range.")]
    public void CreateSaturating()
    {
        // Assert
        Assert.Equal(UInt256.Zero, WordSaturating(-1));

        Assert.Equal(UInt256.Zero, WordSaturating(Int128.MinValue));

        Assert.Equal(UInt256.MaxValue, WordSaturating(Modulus << 8));

        Assert.Equal(ulong.MaxValue, ulong.CreateSaturating(UInt256.MaxValue));

        Assert.Equal(int.MaxValue, int.CreateSaturating(UInt256.MaxValue));
    }

    [Fact(DisplayName = "Truncating Creation Keeps The Low Bits In Two's Complement.")]
    public void CreateTruncating()
    {
        // Arrange
        var Wide = Word((BigInteger.One << 64) + 5);

        // Assert
        Assert.Equal(UInt256.MaxValue, WordTruncating(-1));

        Assert.Equal(Negative(2), WordTruncating(-2L));

        Assert.Equal(new UInt256(5), WordTruncating(Modulus + 5));

        Assert.Equal(5UL, ulong.CreateTruncating(Wide));

        Assert.Equal(-1, int.CreateTruncating(UInt256.MaxValue));
    }

    [Fact(DisplayName = "Floating-Point Conversion Is Not Supported.")]
    public void CreateFromFloatingPoint()
    {
        // Assert
        Assert.Throws<NotSupportedException>(() => WordChecked(1.5));

        Assert.Throws<NotSupportedException>(() => double.CreateChecked(UInt256.One));
    }

    // The generic math Create methods are interface members with a default body, so they are
    // reachable only through a type parameter, as generic code reaches them.
    private static UInt256 WordChecked<TOther>(TOther Value) where TOther : INumberBase<TOther> => Create<UInt256, TOther>.Checked(Value);

    private static UInt256 WordSaturating<TOther>(TOther Value) where TOther : INumberBase<TOther> => Create<UInt256, TOther>.Saturating(Value);

    private static UInt256 WordTruncating<TOther>(TOther Value) where TOther : INumberBase<TOther> => Create<UInt256, TOther>.Truncating(Value);

    private static class Create<TNumber, TOther>
        where TNumber : INumberBase<TNumber>
        where TOther : INumberBase<TOther>
    {
        public static TNumber Checked(TOther Value) => TNumber.CreateChecked(Value);

        public static TNumber Saturating(TOther Value) => TNumber.CreateSaturating(Value);

        public static TNumber Truncating(TOther Value) => TNumber.CreateTruncating(Value);
    }

    private static TNumber Factorial<TNumber>(int Count) where TNumber : INumber<TNumber>
    {
        var Result = TNumber.One;

        var Factor = TNumber.One;

        for (var Index = 1; Index <= Count; Index++)
        {
            Result *= Factor;

            Factor++;
        }

        return Result;
    }

    private static class Identity<TNumber> where TNumber : IBinaryInteger<TNumber>, IMinMaxValue<TNumber>
    {
        public static TNumber Additive => TNumber.AdditiveIdentity;

        public static TNumber Multiplicative => TNumber.MultiplicativeIdentity;

        public static TNumber Largest => TNumber.MaxValue;

        public static TNumber Smallest => TNumber.MinValue;

        public static TNumber AllBits => TNumber.AllBitsSet;
    }
}
