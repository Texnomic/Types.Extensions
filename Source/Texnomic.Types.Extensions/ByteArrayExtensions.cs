namespace Texnomic.Types.Extensions;

/// <summary>
/// Extension methods for <see cref="byte"/> arrays.
/// </summary>
public static class ByteArrayExtensions
{
    extension(byte[] Bytes)
    {
        /// <summary>Returns a <see cref="ReadOnlySpan{T}"/> view of the array.</summary>
        public ReadOnlySpan<byte> AsReadOnlySpan() => new(Bytes);

        /// <summary>Returns a <see cref="ReadOnlyMemory{T}"/> view of the array.</summary>
        public ReadOnlyMemory<byte> AsReadOnlyMemory() => new(Bytes);

        /// <summary>Decodes the buffer as a packed sequence of 32-byte words.</summary>
        /// <exception cref="ArgumentException">The length is not a multiple of 32 bytes.</exception>
        public UInt256[] ToUInt256Array(bool IsBigEndian = true) => Bytes.AsReadOnlySpan().ToUInt256Array(IsBigEndian);

        /// <summary>
        /// Decodes the buffer as one unsigned 256-bit word. A buffer shorter than 32 bytes is
        /// zero-extended.
        /// </summary>
        /// <exception cref="ArgumentException">The buffer is longer than 32 bytes. Use <c>ToBigInteger</c> for longer values.</exception>
        public UInt256 ToUInt256(bool IsBigEndian = true) => Bytes.AsReadOnlySpan().ToUInt256(IsBigEndian);

        /// <summary>Decodes the buffer as an unsigned integer of any length.</summary>
        public BigInteger ToBigInteger(bool IsBigEndian = true) => new(Bytes, true, IsBigEndian);

        /// <summary>
        /// Decodes the buffer as one signed 256-bit word in two's complement: the sign is bit 255
        /// of the full word. A buffer shorter than 32 bytes is zero-extended first, so it is
        /// never negative; one byte <c>0xff</c> is 255.
        /// </summary>
        /// <exception cref="ArgumentException">The buffer is longer than 32 bytes.</exception>
        public Int256 ToInt256(bool IsBigEndian = true) => Bytes.ToUInt256(IsBigEndian).AsSigned();

        /// <summary>Decodes the buffer as an unsigned 32-bit integer.</summary>
        public uint ToUInt32(bool IsBigEndian = true) => (uint)Bytes.ToBigInteger(IsBigEndian);

        /// <summary>
        /// Decodes the buffer as a signed 32-bit integer.
        /// A buffer of exactly 4 bytes, the width of the result, or of exactly 32 bytes, an ABI
        /// word, is two's complement and may be negative. Any other length is an unsigned
        /// value, zero-extended: one byte <c>0xff</c> is 255.
        /// </summary>
        /// <exception cref="OverflowException">The value does not fit in <see cref="int"/>.</exception>
        public int ToInt32(bool IsBigEndian = true) => Bytes.AsReadOnlySpan().ToInt32(IsBigEndian);

        /// <summary>
        /// Decodes the buffer as a signed 64-bit integer.
        /// A buffer of exactly 8 bytes, the width of the result, or of exactly 32 bytes, an ABI
        /// word, is two's complement and may be negative. Any other length is an unsigned
        /// value, zero-extended: one byte <c>0xff</c> is 255.
        /// </summary>
        /// <exception cref="OverflowException">The value does not fit in <see cref="long"/>.</exception>
        public long ToInt64(bool IsBigEndian = true) => Bytes.AsReadOnlySpan().ToInt64(IsBigEndian);

        /// <summary>Decodes the buffer as an unsigned 64-bit integer.</summary>
        public ulong ToUInt64(bool IsBigEndian = true) => (ulong)Bytes.ToBigInteger(IsBigEndian);

        /// <summary>Interprets the buffer as a boolean — any non-zero magnitude maps to <c>true</c>.</summary>
        public bool ToBool(bool IsBigEndian = true) => Bytes.ToBigInteger(IsBigEndian) > 0;

        /// <summary>Formats the buffer as a lowercase hexadecimal string.</summary>
        public string AsHex(bool Prefixed = true)
            => Prefixed
                ? $"0x{Convert.ToHexString(Bytes).ToLower()}"
                : Convert.ToHexString(Bytes).ToLower();

        /// <summary>
        /// Formats the buffer as a fixed-width lowercase hexadecimal string, left-padded with
        /// zero nibbles to reach exactly <paramref name="Width"/> bytes of output.
        /// </summary>
        public string AsPaddedHex(int Width, bool Prefixed = true)
            => Bytes.AsReadOnlySpan().AsPaddedHex(Width, Prefixed);

        /// <summary>Encodes the buffer as a standard Base64 string.</summary>
        public string AsBase64()
            => Convert.ToBase64String(Bytes);

        public byte[] Decompress()
        {
            using var InputStream = MemoryStreamManager.Shared.GetStream(Bytes);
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

        public async ValueTask<byte[]> DecompressAsync()
        {
            await using var InputStream = MemoryStreamManager.Shared.GetStream(Bytes);
            await using var OutputStream = MemoryStreamManager.Shared.GetStream();
            await using var BrotliStream = new BrotliStream(InputStream, CompressionMode.Decompress, true);
            await BrotliStream.CopyToAsync(OutputStream);
            return OutputStream.ToArray();
        }

        public async ValueTask<byte[]> CompressAsync()
        {
            await using var OutputStream = MemoryStreamManager.Shared.GetStream();
            await using var BrotliStream = new BrotliStream(OutputStream, CompressionLevel.SmallestSize, true);
            await BrotliStream.WriteAsync(Bytes);
            await BrotliStream.FlushAsync();
            return OutputStream.ToArray();
        }
    }
}
