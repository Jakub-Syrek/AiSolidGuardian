using AiSolidGuardian.Models;
using AiSolidGuardian.Services;
using AiSolidGuardian.Tests.TestHelpers;
using FluentAssertions;

namespace AiSolidGuardian.Tests.Services;

public sealed class MicroCommitFilterTests
{
    private static MicroCommitFilter Build(Action<MicroCommitOptions>? configure = null)
    {
        var options = new GuardianOptions();
        configure?.Invoke(options.MicroCommit);
        return new MicroCommitFilter(OptionsHelper.Wrap(options));
    }

    [Fact]
    public void Skips_When_NoReviewableFiles()
    {
        var filter = Build(m => m.MinChangedLines = 5);
        var commit = CommitDiffFactory.Create(files: Array.Empty<FileChange>(), totalAdded: 0, totalRemoved: 0);

        filter.GetSkipReason(commit).Should().Contain("No reviewable files");
    }

    [Fact]
    public void Skips_When_OnlyDocumentationFiles()
    {
        var filter = Build(m =>
        {
            m.MinChangedLines = 1;
            m.DocOnlyExtensions = new List<string> { ".md" };
        });
        var commit = CommitDiffFactory.Create(
            files: new List<FileChange> { new("README.md", "Modified", 20, 0) },
            totalAdded: 20,
            totalRemoved: 0);

        filter.GetSkipReason(commit).Should().Contain("documentation");
    }

    [Fact]
    public void Skips_When_ChangesUnderThreshold()
    {
        var filter = Build(m => m.MinChangedLines = 20);
        var commit = CommitDiffFactory.Create(totalAdded: 3, totalRemoved: 2);

        filter.GetSkipReason(commit).Should().Contain("below threshold");
    }

    [Fact]
    public void Skips_When_DiffIsWhitespaceOnly()
    {
        var filter = Build(m =>
        {
            m.MinChangedLines = 1;
            m.IgnoreWhitespaceOnly = true;
        });
        var commit = CommitDiffFactory.Create(
            unifiedDiff: "+ \n-   \n+\t\n",
            totalAdded: 20,
            totalRemoved: 20);

        filter.GetSkipReason(commit).Should().Contain("whitespace");
    }

    [Fact]
    public void Allows_SubstantiveCommits()
    {
        var filter = Build(m => m.MinChangedLines = 5);
        var commit = CommitDiffFactory.Create(totalAdded: 12, totalRemoved: 3);

        filter.GetSkipReason(commit).Should().BeNull();
    }
}
