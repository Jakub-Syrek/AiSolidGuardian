using AiSolidGuardian.Models;
using AiSolidGuardian.Services;
using AiSolidGuardian.Tests.TestHelpers;
using FluentAssertions;

namespace AiSolidGuardian.Tests.Services;

public sealed class MarkdownAnalysisReporterTests
{
    [Fact]
    public async Task ReportAsync_Writes_Markdown_To_File()
    {
        var reporter = new MarkdownAnalysisReporter();
        var commit = CommitDiffFactory.Create();
        var result = new AnalysisResult(
            Commit: commit,
            Verdict: AnalysisVerdict.Analyzed,
            SkipReason: null,
            SolidFindings: new List<SolidFinding>
            {
                new("SRP", "ok", "Function has one job."),
                new("OCP", "warning", "Switch over type may need polymorphism."),
            },
            PatternSuggestions: new List<PatternSuggestion>
            {
                new("Strategy", "Replace the switch with a strategy map.", "interface IFoo { void Do(); }"),
            },
            OverallSummary: "Clean change with a minor smell.",
            OverallScore: 8,
            RawModelOutput: "{}");

        var outputPath = Path.Combine(Path.GetTempPath(), $"aisg-{Guid.NewGuid():N}.md");
        try
        {
            await reporter.ReportAsync(result, outputPath, CancellationToken.None);
            var rendered = await File.ReadAllTextAsync(outputPath);

            rendered.Should().Contain("# AiSolidGuardian report");
            rendered.Should().Contain("0123456");
            rendered.Should().Contain("**Overall score:** 8 / 10");
            rendered.Should().Contain("| SRP | ok |");
            rendered.Should().Contain("Strategy");
        }
        finally
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }
    }

    [Fact]
    public async Task ReportAsync_Renders_Skip_Reason_For_Skipped_Result()
    {
        var reporter = new MarkdownAnalysisReporter();
        var skipped = AnalysisResult.Skip(CommitDiffFactory.Create(), "Too small.");

        var outputPath = Path.Combine(Path.GetTempPath(), $"aisg-{Guid.NewGuid():N}.md");
        try
        {
            await reporter.ReportAsync(skipped, outputPath, CancellationToken.None);
            var rendered = await File.ReadAllTextAsync(outputPath);

            rendered.Should().Contain("Skipped: Too small.");
            rendered.Should().NotContain("Overall score");
        }
        finally
        {
            if (File.Exists(outputPath))
            {
                File.Delete(outputPath);
            }
        }
    }
}
