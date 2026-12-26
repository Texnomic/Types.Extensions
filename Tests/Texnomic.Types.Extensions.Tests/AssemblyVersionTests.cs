namespace Texnomic.Types.Extensions.Tests;

public sealed class AssemblyVersionTests
{
    [Fact(DisplayName = "The Library Assembly Reports Major Version 2.")]
    public void MajorVersion()
    {
        // Arrange
        var Assembly = typeof(UInt256).Assembly;

        // Act
        var Version = Assembly.GetName().Version;

        // Assert
        Assert.NotNull(Version);

        Assert.Equal(2, Version.Major);

        Assert.Equal(0, Version.Minor);

        Assert.Equal(0, Version.Build);
    }
}
