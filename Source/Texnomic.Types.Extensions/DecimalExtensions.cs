namespace Texnomic.Types.Extensions;

/// <summary>
/// Extension methods for <see cref="decimal"/> values.
/// </summary>
public static class DecimalExtensions
{
    /// <summary>
    /// Formats the value as a lowercase hexadecimal string prefixed with <c>0x</c>.
    /// </summary>
    /// <param name="Value">The value to format.</param>
    /// <returns>The hexadecimal representation produced by the standard <c>x</c> format specifier.</returns>
    public static string AsHex(this decimal Value) => $"0x{Value:x}";
}
