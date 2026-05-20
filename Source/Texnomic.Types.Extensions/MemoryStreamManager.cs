namespace Texnomic.Types.Extensions;

/// <summary>
/// Process-wide access to a shared <see cref="RecyclableMemoryStreamManager"/>. All Brotli
/// compression and decompression paths in this library acquire their backing streams from
/// <see cref="Shared"/>; consumers are free to use the same manager for their own pooling needs
/// so a single set of buffer pools serves the whole process.
/// </summary>
/// <example>
/// <code>
/// using var Stream = MemoryStreamManager.Shared.GetStream();
/// Stream.Write(Payload);
/// </code>
/// </example>
public static class MemoryStreamManager
{
    /// <summary>
    /// The shared <see cref="RecyclableMemoryStreamManager"/> instance. Thread-safe; designed
    /// to live for the lifetime of the process.
    /// </summary>
    public static RecyclableMemoryStreamManager Shared { get; } = new();
}
