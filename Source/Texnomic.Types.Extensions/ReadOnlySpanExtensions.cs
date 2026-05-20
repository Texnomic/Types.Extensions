namespace Texnomic.Types.Extensions;

/// <summary>
/// Generic slicing helpers for <see cref="ReadOnlySpan{T}"/>, including bounds-safe variants
/// that clamp instead of throwing when the requested range exceeds the span length.
/// </summary>
public static class ReadOnlySpanExtensions
{
    extension<T>(ReadOnlySpan<T> ReadOnlySpan)
    {
        /// <summary>Returns the first <paramref name="Count"/> elements. Throws if <paramref name="Count"/> exceeds the span length.</summary>
        public ReadOnlySpan<T> Take(int Count) => ReadOnlySpan[..Count];

        /// <summary>Returns the slice beginning at <paramref name="Index"/>. Throws if <paramref name="Index"/> exceeds the span length.</summary>
        public ReadOnlySpan<T> Skip(int Index) => ReadOnlySpan[Index..];

        /// <summary>
        /// Returns the first <paramref name="Count"/> elements, or the full span if it is shorter
        /// than <paramref name="Count"/>. Never throws.
        /// </summary>
        public ReadOnlySpan<T> SafeTake(int Count) => ReadOnlySpan.Length >= Count ? ReadOnlySpan[..Count] : ReadOnlySpan;

        /// <summary>
        /// Returns the slice beginning at <paramref name="Index"/>, or an empty span if
        /// <paramref name="Index"/> is past the end. Never throws.
        /// </summary>
        public ReadOnlySpan<T> SafeSkip(int Index) => ReadOnlySpan.Length - 1 >= Index ? ReadOnlySpan[Index..] : [];
    }
}
