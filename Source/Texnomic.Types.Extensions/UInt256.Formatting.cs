namespace Texnomic.Types.Extensions;

public readonly partial struct UInt256
{
    private const NumberStyles RadixStyles = NumberStyles.AllowHexSpecifier | NumberStyles.AllowBinarySpecifier;

    // ───────────────────────────── Formatting ─────────────────────────────

    /// <summary>
    /// Formats the value as <c>0x</c>-prefixed lowercase hexadecimal with no leading zeros, the
    /// Ethereum JSON-RPC quantity encoding. Zero is <c>0x0</c>.
    /// </summary>
    public override string ToString() => $"0x{ToHex(Uppercase: false, MinimumDigits: 1)}";

    /// <summary>
    /// Formats the value as lowercase hexadecimal with no leading zeros, with or without the
    /// <c>0x</c> prefix. The text is the same as <c>BigInteger.AsHex</c> gives for the same
    /// value; zero is <c>0x0</c>, or <c>0</c> without the prefix.
    /// </summary>
    /// <param name="Prefixed">Whether to write the <c>0x</c> prefix.</param>
    public string AsHex(bool Prefixed = true)
        => Prefixed
            ? ToString()
            : ToHex(Uppercase: false, MinimumDigits: 1);

    /// <summary>
    /// Formats the value as lowercase hexadecimal of exactly <paramref name="Width"/> bytes,
    /// left-padded with zeros: <c>Width * 2</c> digits. The text is the same as
    /// <c>BigInteger.AsPaddedHex</c> gives for the same value.
    /// </summary>
    /// <param name="Width">The number of bytes to write; 32 for a full word, 20 for an address.</param>
    /// <param name="Prefixed">Whether to write the <c>0x</c> prefix.</param>
    /// <exception cref="ArgumentOutOfRangeException">The value needs more than <paramref name="Width"/> bytes.</exception>
    public string AsPaddedHex(int Width, bool Prefixed = true)
        => ToBigInteger().AsPaddedHex(Width, Prefixed);

    /// <summary>
    /// Formats the value with a standard numeric format string. A null or empty format gives
    /// the same text as <see cref="ToString()"/>. <c>x</c>, <c>X</c> and <c>b</c> give unprefixed
    /// hexadecimal or binary digits, padded to the precision if one follows the letter. Every
    /// other format (<c>D</c>, <c>N</c>, <c>R</c> and so on) is that of <see cref="BigInteger"/>.
    /// </summary>
    /// <param name="format">The format string, or null.</param>
    /// <param name="formatProvider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="FormatException">The precision in <paramref name="format"/> is not a number.</exception>
    public string ToString(string format, IFormatProvider formatProvider)
    {
        if (string.IsNullOrEmpty(format))
            return ToString();

        var Specifier = format[0];

        if (Specifier is not ('x' or 'X' or 'b' or 'B'))
            return ToBigInteger().ToString(format, formatProvider ?? CultureInfo.InvariantCulture);

        var MinimumDigits = format.Length is 1
            ? 1
            : Math.Max(1, int.Parse(format.AsSpan(1), NumberStyles.None, CultureInfo.InvariantCulture));

        return Specifier switch
        {
            'x' => ToHex(Uppercase: false, MinimumDigits),
            'X' => ToHex(Uppercase: true, MinimumDigits),
            _ => ToBinary(MinimumDigits),
        };
    }

    /// <summary>Formats the value into a character span. See <see cref="ToString(string, IFormatProvider)"/> for the formats.</summary>
    /// <param name="destination">The buffer to write to.</param>
    /// <param name="charsWritten">The number of characters written, or 0 on failure.</param>
    /// <param name="format">The format string, or empty.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <returns><c>false</c> when <paramref name="destination"/> is too short.</returns>
    public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider provider)
    {
        var Formatted = ToString(format.ToString(), provider);

        if (Formatted.TryCopyTo(destination) is false)
        {
            charsWritten = 0;

            return false;
        }

        charsWritten = Formatted.Length;

        return true;
    }

    private string ToHex(bool Uppercase, int MinimumDigits)
    {
        Span<byte> Buffer = stackalloc byte[Size];

        WriteBigEndian(Buffer);

        var Text = Uppercase
            ? Convert.ToHexString(Buffer)
            : Convert.ToHexStringLower(Buffer);

        return Text.TrimStart('0').PadLeft(MinimumDigits, '0');
    }

    private string ToBinary(int MinimumDigits)
    {
        Span<char> Buffer = stackalloc char[BitCount];

        for (var Index = 0; Index < BitCount; Index++)
            Buffer[BitCount - 1 - Index] = TestBit(Index) ? '1' : '0';

        ReadOnlySpan<char> Digits = Buffer;

        return Digits.TrimStart('0').ToString().PadLeft(MinimumDigits, '0');
    }

    // ───────────────────────────── Parsing ─────────────────────────────

    /// <summary>
    /// Parses a decimal integer, or a hexadecimal one when the text starts with <c>0x</c>, so
    /// the output of <see cref="ToString()"/> parses back.
    /// </summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is null.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a number.</exception>
    /// <exception cref="OverflowException">The number is negative or needs more than 256 bits.</exception>
    public static UInt256 Parse(string s, IFormatProvider provider) => Parse(s, DefaultStyle(s), provider);

    /// <summary>Parses a decimal integer, or a hexadecimal one when the text starts with <c>0x</c>.</summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="FormatException"><paramref name="s"/> is not a number.</exception>
    /// <exception cref="OverflowException">The number is negative or needs more than 256 bits.</exception>
    public static UInt256 Parse(ReadOnlySpan<char> s, IFormatProvider provider) => Parse(s, DefaultStyle(s), provider);

    /// <summary>
    /// Parses an integer in the given style. With <see cref="NumberStyles.AllowHexSpecifier"/>
    /// the digits are always read as unsigned and may carry a <c>0x</c> prefix, so the output
    /// of <see cref="ToString()"/> parses back.
    /// </summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="style">The permitted number style.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is null.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a number in that style.</exception>
    /// <exception cref="OverflowException">The number is negative or needs more than 256 bits.</exception>
    public static UInt256 Parse(string s, NumberStyles style, IFormatProvider provider)
    {
        ArgumentNullException.ThrowIfNull(s);

        return Parse(s.AsSpan(), style, provider);
    }

    /// <summary>
    /// Parses an integer in the given style. With <see cref="NumberStyles.AllowHexSpecifier"/>
    /// the digits are always read as unsigned and may carry a <c>0x</c> prefix.
    /// </summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="style">The permitted number style.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="FormatException"><paramref name="s"/> is not a number in that style.</exception>
    /// <exception cref="OverflowException">The number is negative or needs more than 256 bits.</exception>
    public static UInt256 Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider provider)
    {
        if (TryParseBigInteger(s, style, provider, out var Parsed) is false)
            throw new FormatException($"The Text Is Not A Valid {nameof(UInt256)}.");

        return FromBigInteger(Parsed);
    }

    /// <summary>Tries to parse a decimal integer, or a hexadecimal one when the text starts with <c>0x</c>.</summary>
    /// <param name="s">The text to parse, or null.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <param name="result">The parsed value, or zero on failure.</param>
    /// <returns><c>false</c> when the text is not a number or does not fit.</returns>
    public static bool TryParse(string s, IFormatProvider provider, out UInt256 result)
        => TryParse(s, DefaultStyle(s), provider, out result);

    /// <summary>Tries to parse a decimal integer, or a hexadecimal one when the text starts with <c>0x</c>.</summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <param name="result">The parsed value, or zero on failure.</param>
    /// <returns><c>false</c> when the text is not a number or does not fit.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider provider, out UInt256 result)
        => TryParse(s, DefaultStyle(s), provider, out result);

    /// <summary>Tries to parse an integer in the given style.</summary>
    /// <param name="s">The text to parse, or null.</param>
    /// <param name="style">The permitted number style.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <param name="result">The parsed value, or zero on failure.</param>
    /// <returns><c>false</c> when the text is null, is not a number in that style, or does not fit.</returns>
    public static bool TryParse(string s, NumberStyles style, IFormatProvider provider, out UInt256 result)
        => TryParse(s.AsSpan(), style, provider, out result);

    /// <summary>Tries to parse an integer in the given style.</summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="style">The permitted number style.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <param name="result">The parsed value, or zero on failure.</param>
    /// <returns><c>false</c> when the text is not a number in that style or does not fit.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider provider, out UInt256 result)
    {
        result = default;

        if (TryParseBigInteger(s, style, provider, out var Parsed) is false)
            return false;

        if (Parsed.Sign < 0 || Parsed.GetByteCount(isUnsigned: true) > Size)
            return false;

        result = FromBigInteger(Parsed);

        return true;
    }

    /// <summary>
    /// The style the overloads without a <see cref="NumberStyles"/> argument use: hexadecimal
    /// for text that starts with <c>0x</c> after any leading white space, otherwise decimal.
    /// </summary>
    private static NumberStyles DefaultStyle(ReadOnlySpan<char> Text)
        => Text.TrimStart().StartsWith("0x", StringComparison.OrdinalIgnoreCase)
            ? NumberStyles.HexNumber
            : NumberStyles.Integer;

    private static bool TryParseBigInteger(ReadOnlySpan<char> Text, NumberStyles Style, IFormatProvider Provider, out BigInteger Parsed)
    {
        // No provider means the invariant culture, for parsing as for formatting.
        Provider ??= CultureInfo.InvariantCulture;

        if ((Style & RadixStyles) is 0)
            return BigInteger.TryParse(Text, Style, Provider, out Parsed);

        // BigInteger reads hexadecimal and binary digits as two's complement, so "ff" is -1.
        // A leading zero digit makes every input non-negative.
        var Digits = Text;

        if ((Style & NumberStyles.AllowLeadingWhite) is not 0)
            Digits = Digits.TrimStart();

        if ((Style & NumberStyles.AllowHexSpecifier) is not 0 && Digits.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            Digits = Digits[2..];

        if (Digits.IsEmpty || char.IsWhiteSpace(Digits[0]))
        {
            Parsed = default;

            return false;
        }

        return BigInteger.TryParse(string.Concat("0", Digits), Style, Provider, out Parsed);
    }
}
