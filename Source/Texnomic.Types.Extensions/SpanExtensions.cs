namespace Texnomic.Types.Extensions;

/// <summary>
/// Generic slicing helpers for writable <see cref="Span{T}"/>.
/// </summary>
public static class SpanExtensions
{
    extension<T>(Span<T> Span)
    {
        /// <summary>Returns the first <paramref name="Count"/> elements. Throws if <paramref name="Count"/> exceeds the span length.</summary>
        public Span<T> Take(int Count) => Span[..Count];

        /// <summary>Returns the slice beginning at <paramref name="Index"/>. Throws if <paramref name="Index"/> exceeds the span length.</summary>
        public Span<T> Skip(int Index) => Span[Index..];
    }
}
