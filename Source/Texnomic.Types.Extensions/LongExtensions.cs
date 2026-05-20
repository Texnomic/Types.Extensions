using System.Buffers.Binary;

namespace Texnomic.Types.Extensions;

public static class LongExtensions
{
    extension(long Value)
    {
        public byte[] ToBytes(bool IsBigEndian = true)
        {
            var Bytes = BitConverter.GetBytes(Value);

            if (IsBigEndian && BitConverter.IsLittleEndian) Array.Reverse(Bytes);

            return Bytes;
        }

        /// <summary>Attempts to write the value as an 8-byte payload into <paramref name="Destination"/>.</summary>
        public bool TryWriteBytes(Span<byte> Destination, out int BytesWritten, bool IsBigEndian = true)
        {
            if (Destination.Length < sizeof(long))
            {
                BytesWritten = 0;
                return false;
            }

            if (IsBigEndian)
                BinaryPrimitives.WriteInt64BigEndian(Destination, Value);
            else
                BinaryPrimitives.WriteInt64LittleEndian(Destination, Value);

            BytesWritten = sizeof(long);
            return true;
        }

        public string AsHex() => $"0x{Value:x}";
    }

    public static string AsHex(this ulong Value) => $"0x{Value:x}";

    /// <summary>Encodes an unsigned 64-bit integer as an 8-byte buffer with the requested endianness.</summary>
    public static byte[] ToBytes(this ulong Value, bool IsBigEndian = true)
    {
        var Bytes = new byte[sizeof(ulong)];

        if (IsBigEndian)
            BinaryPrimitives.WriteUInt64BigEndian(Bytes, Value);
        else
            BinaryPrimitives.WriteUInt64LittleEndian(Bytes, Value);

        return Bytes;
    }

    /// <summary>Attempts to write an unsigned 64-bit integer into <paramref name="Destination"/>.</summary>
    public static bool TryWriteBytes(this ulong Value, Span<byte> Destination, out int BytesWritten, bool IsBigEndian = true)
    {
        if (Destination.Length < sizeof(ulong))
        {
            BytesWritten = 0;
            return false;
        }

        if (IsBigEndian)
            BinaryPrimitives.WriteUInt64BigEndian(Destination, Value);
        else
            BinaryPrimitives.WriteUInt64LittleEndian(Destination, Value);

        BytesWritten = sizeof(ulong);
        return true;
    }
}
