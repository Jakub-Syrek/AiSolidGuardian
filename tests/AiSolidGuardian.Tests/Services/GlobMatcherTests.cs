using AiSolidGuardian.Services;
using FluentAssertions;

namespace AiSolidGuardian.Tests.Services;

public sealed class GlobMatcherTests
{
    [Theory]
    [InlineData("src/Foo.cs", "**/*.cs", true)]
    [InlineData("src/sub/Foo.cs", "**/*.cs", true)]
    [InlineData("Foo.cs", "**/*.cs", true)]
    [InlineData("src\\Foo.cs", "**/*.cs", true)]
    [InlineData("README.md", "**/*.cs", false)]
    [InlineData("src/bin/Debug/Foo.dll", "**/bin/**", true)]
    [InlineData("src/obj/project.assets.json", "**/obj/**", true)]
    [InlineData("src/Foo.Designer.cs", "**/*.Designer.cs", true)]
    [InlineData("package-lock.json", "**/package-lock.json", true)]
    [InlineData("nested/deep/package-lock.json", "**/package-lock.json", true)]
    [InlineData("nested/deep/file.min.js", "**/*.min.js", true)]
    [InlineData("nested/deep/file.js", "**/*.min.js", false)]
    public void MatchesAny_RespectsGlobs(string path, string pattern, bool expected) =>
        GlobMatcher.MatchesAny(path, new[] { pattern }).Should().Be(expected);

    [Fact]
    public void MatchesAny_EmptyPatterns_ReturnsFalse() =>
        GlobMatcher.MatchesAny("src/Foo.cs", Array.Empty<string>()).Should().BeFalse();

    [Fact]
    public void MatchesAny_NormalisesBackslashesToForwardSlash() =>
        GlobMatcher.MatchesAny("src\\bin\\app.dll", new[] { "**/bin/**" }).Should().BeTrue();
}
