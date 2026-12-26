namespace Texnomic.Types.Extensions;

public readonly partial struct Int256
{
    private const NumberStyles RadixStyles = NumberStyles.AllowHexSpecifier | NumberStyles.AllowBinarySpecifier;

    // ───────────────────────────── Formatting ─────────────────────────────

    /// <summary>
    /// Formats the value as its two's complement word: <c>0x</c> and exactly 64 lowercase
    /// hexadecimal digits, the same text as <see cref="AsHex"/>. -1 is <c>0x</c> and 64
    /// <c>f</c> digits. The text parses back.
    /// </summary>
    /// <remarks>
    /// This matches <see cref="UInt256.ToString()"/>, which also writes <c>0x</c> hexadecimal,
    /// except that the word is never shortened: a shorter form of a negative value could not
    /// be told apart from a positive one. For a decimal integer with a minus sign use
    /// <c>ToString("D", null)</c>.
    /// </remarks>
    public override string ToString() => AsHex();

    /// <summary>
    /// Formats the value as its two's complement word: exactly 64 lowercase hexadecimal
    /// digits, with or without the <c>0x</c> prefix. -1 is 64 <c>f</c> digits and 255 is 62
    /// zeros and <c>ff</c>. The text is the same as <c>BigInteger.AsInt256Hex</c> gives.
    /// </summary>
    /// <param name="Prefixed">Whether to write the <c>0x</c> prefix.</param>
    public string AsHex(bool Prefixed = true) => Bits.AsPaddedHex(Size, Prefixed);

    /// <summary>
    /// Formats the value with a standard numeric format string. A null or empty format gives the
    /// same text as <see cref="ToString()"/>, the <c>0x</c> word; <c>D</c> gives a decimal integer. <c>x</c>, <c>X</c> and <c>b</c> give the unprefixed hexadecimal or binary
    /// digits of the two's complement word, as on <see cref="Int128"/>: a negative value shows
    /// all 64 or 256 digits. Every other format (<c>D</c>, <c>N</c>, <c>R</c> and so on) is that
    /// of <see cref="BigInteger"/>.
    /// </summary>
    /// <param name="format">The format string, or null.</param>
    /// <param name="formatProvider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="FormatException">The precision in <paramref name="format"/> is not a number.</exception>
    public string ToString(string format, IFormatProvider formatProvider)
    {
        var Provider = formatProvider ?? CultureInfo.InvariantCulture;

        if (string.IsNullOrEmpty(format))
            return AsHex();

        return format[0] is 'x' or 'X' or 'b' or 'B'
            ? Bits.ToString(format, Provider)
            : ToBigInteger().ToString(format, Provider);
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

    // ───────────────────────────── Parsing ─────────────────────────────

    /// <summary>
    /// Parses a decimal integer with an optional sign, or, when the text starts with
    /// <c>0x</c>, a two's complement word of up to 64 hexadecimal digits. A word shorter than
    /// 64 digits is zero-extended, so <c>0xff</c> is 255 and only a full word can be negative.
    /// </summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is null.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a number.</exception>
    /// <exception cref="OverflowException">The number is outside the range of the type.</exception>
    public static Int256 Parse(string s, IFormatProvider provider) => Parse(s, DefaultStyle(s), provider);

    /// <summary>Parses a decimal integer, or a two's complement word when the text starts with <c>0x</c>.</summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="FormatException"><paramref name="s"/> is not a number.</exception>
    /// <exception cref="OverflowException">The number is outside the range of the type.</exception>
    public static Int256 Parse(ReadOnlySpan<char> s, IFormatProvider provider) => Parse(s, DefaultStyle(s), provider);

    /// <summary>
    /// Parses an integer in the given style. With <see cref="NumberStyles.AllowHexSpecifier"/>
    /// or <see cref="NumberStyles.AllowBinarySpecifier"/> the digits are a two's complement
    /// word, zero-extended when short, and hexadecimal digits may carry a <c>0x</c> prefix.
    /// </summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="style">The permitted number style.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="ArgumentNullException"><paramref name="s"/> is null.</exception>
    /// <exception cref="FormatException"><paramref name="s"/> is not a number in that style.</exception>
    /// <exception cref="OverflowException">The number is outside the range of the type.</exception>
    public static Int256 Parse(string s, NumberStyles style, IFormatProvider provider)
    {
        ArgumentNullException.ThrowIfNull(s);

        return Parse(s.AsSpan(), style, provider);
    }

    /// <summary>
    /// Parses an integer in the given style. With <see cref="NumberStyles.AllowHexSpecifier"/>
    /// or <see cref="NumberStyles.AllowBinarySpecifier"/> the digits are a two's complement
    /// word, zero-extended when short.
    /// </summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="style">The permitted number style.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <exception cref="FormatException"><paramref name="s"/> is not a number in that style.</exception>
    /// <exception cref="OverflowException">The number is outside the range of the type.</exception>
    public static Int256 Parse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider provider)
    {
        var Provider = provider ?? CultureInfo.InvariantCulture;

        if ((style & RadixStyles) is not 0)
            return ParseWord(s, style, Provider);

        if (BigInteger.TryParse(s, style, Provider, out var Parsed) is false)
            throw new FormatException($"The Text Is Not A Valid {nameof(Int256)}.");

        return FromBigInteger(Parsed);
    }

    /// <summary>Tries to parse a decimal integer, or a two's complement word when the text starts with <c>0x</c>.</summary>
    /// <param name="s">The text to parse, or null.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <param name="result">The parsed value, or zero on failure.</param>
    /// <returns><c>false</c> when the text is not a number or does not fit.</returns>
    public static bool TryParse(string s, IFormatProvider provider, out Int256 result)
        => TryParse(s, DefaultStyle(s), provider, out result);

    /// <summary>Tries to parse a decimal integer, or a two's complement word when the text starts with <c>0x</c>.</summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <param name="result">The parsed value, or zero on failure.</param>
    /// <returns><c>false</c> when the text is not a number or does not fit.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider provider, out Int256 result)
        => TryParse(s, DefaultStyle(s), provider, out result);

    /// <summary>Tries to parse an integer in the given style.</summary>
    /// <param name="s">The text to parse, or null.</param>
    /// <param name="style">The permitted number style.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <param name="result">The parsed value, or zero on failure.</param>
    /// <returns><c>false</c> when the text is null, is not a number in that style, or does not fit.</returns>
    public static bool TryParse(string s, NumberStyles style, IFormatProvider provider, out Int256 result)
        => TryParse(s.AsSpan(), style, provider, out result);

    /// <summary>Tries to parse an integer in the given style.</summary>
    /// <param name="s">The text to parse.</param>
    /// <param name="style">The permitted number style.</param>
    /// <param name="provider">Culture-specific formatting, or null for the invariant culture.</param>
    /// <param name="result">The parsed value, or zero on failure.</param>
    /// <returns><c>false</c> when the text is not a number in that style or does not fit.</returns>
    public static bool TryParse(ReadOnlySpan<char> s, NumberStyles style, IFormatProvider provider, out Int256 result)
    {
        result = default;

        var Provider = provider ?? CultureInfo.InvariantCulture;

        if ((style & RadixStyles) is not 0)
        {
            if (UInt256.TryParse(s, style, Provider, out var Word) is false)
                return false;

            result = new Int256(Word);

            return true;
        }

        if (BigInteger.TryParse(s, style, Provider, out var Parsed) is false)
            return false;

        if (Parsed < MinNumber || Parsed > MaxNumber)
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

    /// <summary>Parses hexadecimal or binary digits as an unsigned word and reads its bits as signed.</summary>
    private static Int256 ParseWord(ReadOnlySpan<char> Text, NumberStyles Style, IFormatProvider Provider)
    {
        try
        {
            return new Int256(UInt256.Parse(Text, Style, Provider));
        }
        catch (FormatException Error)
        {
            throw new FormatException($"The Text Is Not A Valid {nameof(Int256)}.", Error);
        }
        catch (OverflowException Error)
        {
            throw new OverflowException($"The Value Does Not Fit In A {nameof(Int256)}.", Error);
        }
    }
}
