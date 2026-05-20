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

        /// <summary>Decodes the buffer as a packed sequence of 32-byte unsigned 256-bit integers.</summary>
        public BigInteger[] ToUInt256Array(bool IsBigEndian = true) => Bytes.AsReadOnlySpan().ToUInt256Array(IsBigEndian);

        /// <summary>Decodes the buffer as a single unsigned 256-bit big integer.</summary>
        public BigInteger ToUInt256(bool IsBigEndian = true) => new(Bytes, true, IsBigEndian);

        /// <summary>Decodes the buffer as a signed 256-bit big integer.</summary>
        public BigInteger ToInt256(bool IsBigEndian = true) => new(Bytes, false, IsBigEndian);

        /// <summary>Decodes the buffer as an unsigned 32-bit integer.</summary>
        public uint ToUInt32(bool IsBigEndian = true) => (uint)Bytes.ToUInt256(IsBigEndian);

        /// <summary>Decodes the buffer as a signed 32-bit integer.</summary>
        public int ToInt32(bool IsBigEndian = true) => (int)Bytes.ToUInt256(IsBigEndian);

        /// <summary>Decodes the buffer as a signed 64-bit integer.</summary>
        public long ToInt64(bool IsBigEndian = true) => (long)Bytes.ToInt256(IsBigEndian);

        /// <summary>Decodes the buffer as an unsigned 64-bit integer.</summary>
        public ulong ToUInt64(bool IsBigEndian = true) => (ulong)Bytes.ToUInt256(IsBigEndian);

        /// <summary>Interprets the buffer as a boolean — any non-zero magnitude maps to <c>true</c>.</summary>
        public bool ToBool(bool IsBigEndian = true) => Bytes.ToUInt256(IsBigEndian) > 0;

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
