namespace Texnomic.Types.Extensions.Tests;

public class BoyerMooreTests
{
    [Theory]
    [InlineData("abracadabra", "abra", new[] { 0, 7 })]
    [InlineData("aaaaaaa", "aa", new[] { 0, 1, 2, 3, 4, 5 })]
    [InlineData("hello world", "xyz", new int[0])]
    [InlineData("abcabcabc", "abc", new[] { 0, 3, 6 })]
    public void BoyerMooreSearch_FindsAllOccurrences(string Haystack, string Needle, int[] Expected)
    {
        var Data = System.Text.Encoding.ASCII.GetBytes(Haystack);
        var Pattern = System.Text.Encoding.ASCII.GetBytes(Needle);

        var Actual = ((ReadOnlySpan<byte>)Data).BoyerMooreSearch(Pattern);

        Assert.Equal(Expected, Actual);
    }

    [Theory]
    [InlineData("abracadabra", "abra", 0)]
    [InlineData("hello world", "world", 6)]
    [InlineData("hello world", "xyz", -1)]
    [InlineData("abc", "", 0)]
    [InlineData("a", "abc", -1)]
    public void BoyerMooreIndexOf_ReturnsFirstMatch(string Haystack, string Needle, int Expected)
    {
        var Data = System.Text.Encoding.ASCII.GetBytes(Haystack);
        var Pattern = System.Text.Encoding.ASCII.GetBytes(Needle);

        var Actual = ((ReadOnlySpan<byte>)Data).BoyerMooreIndexOf(Pattern);

        Assert.Equal(Expected, Actual);
    }

    [Fact]
    public void BoyerMooreSearch_EmptyPatternReturnsEmpty()
    {
        var Data = new byte[] { 1, 2, 3 };
        var Result = ((ReadOnlySpan<byte>)Data).BoyerMooreSearch(ReadOnlySpan<byte>.Empty);
        Assert.Empty(Result);
    }
}
