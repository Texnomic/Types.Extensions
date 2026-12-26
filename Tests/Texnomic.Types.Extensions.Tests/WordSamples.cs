namespace Texnomic.Types.Extensions.Tests;

/// <summary>Real 256-bit values shared by the decoding tests.</summary>
internal static class WordSamples
{
    /// <summary>The hash of the first Ethereum transaction, in block 46147.</summary>
    public const string TransactionHash = "5c504ed432cb51138bcf09aa5e8a410dd4a1e204ef84bfed1be16dfba1b22060";

    /// <summary>10^18, the number of wei in one ether, as one 32-byte word.</summary>
    public static readonly string OneEtherWord = $"{new string('0', 49)}de0b6b3a7640000";

    public static BigInteger TransactionHashNumber => Number(TransactionHash);

    public static byte[] TransactionHashBytes => Convert.FromHexString(TransactionHash);

    /// <summary>Two words as an ERC-20 call would return them: 10^18, then the transaction hash.</summary>
    public static byte[] TwoWords => Convert.FromHexString($"{OneEtherWord}{TransactionHash}");

    public static UInt256[] TwoWordsExpected => [new UInt256(1_000_000_000_000_000_000), UInt256.FromBigInteger(TransactionHashNumber)];

    /// <summary>Reads unsigned hexadecimal digits through <see cref="BigInteger"/>.</summary>
    public static BigInteger Number(string Hex) => BigInteger.Parse($"0{Hex}", NumberStyles.HexNumber, CultureInfo.InvariantCulture);
}
