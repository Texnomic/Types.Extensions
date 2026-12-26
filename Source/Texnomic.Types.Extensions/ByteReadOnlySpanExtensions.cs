namespace Texnomic.Types.Extensions;

/// <summary>
/// Extension methods for <see cref="ReadOnlySpan{T}"/> of <see cref="byte"/>.
/// </summary>
public static class ByteReadOnlySpanExtensions
{
    extension(ReadOnlySpan<byte> Bytes)
    {
        /// <summary>Decodes the span as a packed sequence of 32-byte words.</summary>
        /// <exception cref="ArgumentException">The length is not a multiple of 32 bytes.</exception>
        public UInt256[] ToUInt256Array(bool IsBigEndian = true)
        {
            if (Bytes.Length % UInt256.Size is not 0)
                throw new ArgumentException($"A Sequence Of Words Takes A Multiple Of {UInt256.Size} Bytes, Got {Bytes.Length}.");

            var Length = Bytes.Length / UInt256.Size;

            var Result = new UInt256[Length];

            for (var Count = 0; Count < Length; Count++)
            {
                Result[Count] = Bytes.SkipWord(Count).TakeWord().ToUInt256(IsBigEndian);
            }

            return Result;
        }

        /// <summary>
        /// Returns the 32-byte word at word position <paramref name="Index"/>: bytes
        /// <c>Index * 32</c> to <c>Index * 32 + 31</c>. The index counts words, as
        /// <c>SkipWord</c> counts them; before version 2.0.0 it was a byte offset.
        /// </summary>
        public ReadOnlySpan<byte> TakeWord(int Index = 0) => Bytes.Skip(Index * UInt256.Size).Take(UInt256.Size);

        /// <summary>Skips the first <paramref name="Count"/> 32-byte words.</summary>
        public ReadOnlySpan<byte> SkipWord(int Count = 1) => Bytes.Skip(Count * UInt256.Size);

        /// <summary>
        /// Decodes the span as one unsigned 256-bit word. A span shorter than 32 bytes is
        /// zero-extended.
        /// </summary>
        /// <exception cref="ArgumentException">The span is longer than 32 bytes. Use <c>ToBigInteger</c> for longer values.</exception>
        public UInt256 ToUInt256(bool IsBigEndian = true)
        {
            if (IsBigEndian)
                return new UInt256(Bytes);

            if (Bytes.Length > UInt256.Size)
                throw new ArgumentException($"A {nameof(UInt256)} Takes At Most {UInt256.Size} Bytes, Got {Bytes.Length}.");

            UInt256.TryReadLittleEndian(Bytes, isUnsigned: true, out var Value);

            return Value;
        }

        /// <summary>Decodes the span as an unsigned integer of any length.</summary>
        public BigInteger ToBigInteger(bool IsBigEndian = true) => new(Bytes, true, IsBigEndian);

        /// <summary>
        /// Decodes the span as one signed 256-bit word in two's complement: the sign is bit 255
        /// of the full word. A span shorter than 32 bytes is zero-extended first, so it is
        /// never negative; one byte <c>0xff</c> is 255.
        /// </summary>
        /// <exception cref="ArgumentException">The span is longer than 32 bytes.</exception>
        public Int256 ToInt256(bool IsBigEndian = true) => Bytes.ToUInt256(IsBigEndian).AsSigned();

        /// <summary>Decodes the span as an unsigned 32-bit integer via the 256-bit path.</summary>
        public uint ToUInt32(bool IsBigEndian = true) => (uint)Bytes.ToBigInteger(IsBigEndian);

        /// <summary>
        /// Decodes the span as a signed 32-bit integer.
        /// A span of exactly 4 bytes, the width of the result, or of exactly 32 bytes, an ABI
        /// word, is two's complement and may be negative. Any other length is an unsigned
        /// value, zero-extended: one byte <c>0xff</c> is 255.
        /// </summary>
        /// <exception cref="OverflowException">The value does not fit in <see cref="int"/>.</exception>
        public int ToInt32(bool IsBigEndian = true)
            => Bytes.Length switch
            {
                sizeof(int) => IsBigEndian
                    ? BinaryPrimitives.ReadInt32BigEndian(Bytes)
                    : BinaryPrimitives.ReadInt32LittleEndian(Bytes),
                UInt256.Size => (int)Bytes.ToInt256(IsBigEndian),
                _ => (int)Bytes.ToBigInteger(IsBigEndian),
            };

        /// <summary>
        /// Decodes the span as a signed 64-bit integer.
        /// A span of exactly 8 bytes, the width of the result, or of exactly 32 bytes, an ABI
        /// word, is two's complement and may be negative. Any other length is an unsigned
        /// value, zero-extended: one byte <c>0xff</c> is 255.
        /// </summary>
        /// <exception cref="OverflowException">The value does not fit in <see cref="long"/>.</exception>
        public long ToInt64(bool IsBigEndian = true)
            => Bytes.Length switch
            {
                sizeof(long) => IsBigEndian
                    ? BinaryPrimitives.ReadInt64BigEndian(Bytes)
                    : BinaryPrimitives.ReadInt64LittleEndian(Bytes),
                UInt256.Size => (long)Bytes.ToInt256(IsBigEndian),
                _ => (long)Bytes.ToBigInteger(IsBigEndian),
            };

        /// <summary>Decodes the span as an unsigned 64-bit integer; the bytes are an unsigned value of any length.</summary>
        /// <exception cref="OverflowException">The value does not fit in <see cref="ulong"/>.</exception>
        public ulong ToUInt64(bool IsBigEndian = true) => (ulong)Bytes.ToBigInteger(IsBigEndian);

        /// <summary>Interprets the span as a boolean: any non-zero value of any length is <c>true</c>.</summary>
        public bool ToBool(bool IsBigEndian = true) => Bytes.ToBigInteger(IsBigEndian) > 0;

        /// <summary>Formats the span as a lowercase hexadecimal string, optionally prefixed with <c>0x</c>.</summary>
        public string AsHex(bool Prefixed = true)
            => Prefixed
                ? $"0x{Convert.ToHexString(Bytes).ToLower()}"
                : Convert.ToHexString(Bytes).ToLower();

        /// <summary>
        /// Formats the span as a fixed-width lowercase hexadecimal string, left-padded with zero
        /// nibbles to reach exactly <paramref name="Width"/> bytes of output.
        /// </summary>
        public string AsPaddedHex(int Width, bool Prefixed = true)
        {
            if (Bytes.Length > Width)
                throw new ArgumentOutOfRangeException(nameof(Width), $"Width ({Width}) is smaller than span length ({Bytes.Length}).");

            var Padding = Width - Bytes.Length;
            var Payload = Convert.ToHexString(Bytes).ToLower();

            if (Padding == 0)
                return Prefixed ? $"0x{Payload}" : Payload;

            var Prefix = new string('0', Padding * 2);
            return Prefixed ? $"0x{Prefix}{Payload}" : $"{Prefix}{Payload}";
        }

        /// <summary>Encodes the span as a standard Base64 string.</summary>
        public string AsBase64()
            => Convert.ToBase64String(Bytes);

        public byte[] Decompress()
        {
            using var InputStream = MemoryStreamManager.Shared.GetStream();
            InputStream.Write(Bytes);
            InputStream.Position = 0;
            using var OutputStream = MemoryStreamManager.Shared.GetStream();
            using var BrotliStream = new BrotliStream(InputStream, CompressionMode.Decompress, true);
            BrotliStream.CopyTo(OutputStream);
            return OutputStream.ToArray();
        }

        public byte[] Compress()
        {
            using var OutputStream = MemoryStreamManager.Shared.GetStream();
            using var BrotliStream = new BrotliStream(OutputStream, CompressionLevel.SmallestSize, true);
            BrotliStream.Write(Bytes);
            BrotliStream.Flush();
            return OutputStream.ToArray();
        }
    }

    private const int AlphabetSize = 256; // Byte range

    /// <summary>
    /// Locates the first occurrence of <paramref name="Pattern"/> inside <paramref name="Data"/>
    /// using the Boyer-Moore algorithm. Returns <c>-1</c> when no match exists.
    /// </summary>
    public static int BoyerMooreIndexOf(this ReadOnlySpan<byte> Data, ReadOnlySpan<byte> Pattern)
    {
        if (Pattern.Length == 0) return 0;
        if (Pattern.Length > Data.Length) return -1;

        var BadCharacterTable = BuildBadCharacterTable(Pattern);
        var GoodSuffixTable = BuildGoodSuffixTable(Pattern);

        var S = 0;
        while (S <= (Data.Length - Pattern.Length))
        {
            var J = Pattern.Length - 1;
            while (J >= 0 && Pattern[J] == Data[S + J]) J--;

            if (J < 0) return S;

            S += Math.Max(1, J - Math.Max(BadCharacterTable[Data[S + J]], GoodSuffixTable[J]));
        }

        return -1;
    }

    public static List<int> BoyerMooreSearch(this ReadOnlySpan<byte> Data, ReadOnlySpan<byte> Pattern)
    {
        var Occurrences = new List<int>();

        if (Pattern.Length == 0)
            return Occurrences;

        var BadCharacterTable = BuildBadCharacterTable(Pattern);
        var GoodSuffixTable = BuildGoodSuffixTable(Pattern);

        var S = 0; // Shift of the pattern with respect to text
        while (S <= (Data.Length - Pattern.Length))
        {
            var J = Pattern.Length - 1;

            while (J >= 0 && Pattern[J] == Data[S + J])
                J--;

            if (J < 0)
            {
                Occurrences.Add(S);
                S += (S + Pattern.Length < Data.Length) ? Pattern.Length - BadCharacterTable[Data[S + Pattern.Length]] : 1;
            }
            else
            {
                S += Math.Max(1, J - Math.Max(BadCharacterTable[Data[S + J]], GoodSuffixTable[J]));
            }
        }

        return Occurrences;
    }

    private static int[] BuildBadCharacterTable(ReadOnlySpan<byte> Pattern)
    {
        var Table = new int[AlphabetSize];
        for (var I = 0; I < AlphabetSize; I++)
            Table[I] = -1;
        for (var I = 0; I < Pattern.Length; I++)
            Table[Pattern[I]] = I;
        return Table;
    }

    private static int[] BuildGoodSuffixTable(ReadOnlySpan<byte> Pattern)
    {
        var Length = Pattern.Length;
        var Table = new int[Length];
        var F = new int[Length];
        var S = new int[Length];

        int I, J = Length;
        F[Length - 1] = Length;
        for (I = Length - 2; I >= 0; I--)
        {
            while (J < Length && Pattern[J] != Pattern[I])
            {
                if (S[J] == 0)
                    S[J] = J - I;
                J = F[J];
            }
            F[I] = --J;
        }

        J = F[0];
        for (I = 0; I < Length; I++)
        {
            if (S[I] == 0)
                S[I] = J;
            if (I == J)
                J = F[J];
        }

        for (I = 0; I < Length; I++)
            Table[I] = Length;
        for (I = 0; I < Length - 1; I++)
            Table[Length - 1 - S[I]] = Length - 1 - I;

        return Table;
    }
}
