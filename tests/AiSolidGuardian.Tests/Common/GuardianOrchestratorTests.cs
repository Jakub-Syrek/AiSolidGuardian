using AiSolidGuardian.Common;
using AiSolidGuardian.Models;
using AiSolidGuardian.Services;
using AiSolidGuardian.Tests.TestHelpers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace AiSolidGuardian.Tests.Common;

public sealed class GuardianOrchestratorTests
{
    [Fact]
    public async Task Returns_skipped_when_filter_rejects_commit()
    {
        var diffProvider = Substitute.For<IGitDiffProvider>();
        var filter = Substitute.For<ICommitFilter>();
        var analyzer = Substitute.For<IClaudeAnalyzer>();
        var reporter = new RecordingReporter();

        var commit = CommitDiffFactory.Create();
        diffProvider.GetCommitDiff("repo", "HEAD").Returns(Result<CommitDiff>.Success(commit));
        filter.GetSkipReason(commit).Returns("micro");

        var orchestrator = new GuardianOrchestrator(
            diffProvider,
            filter,
            analyzer,
            new IAnalysisReporter[] { reporter },
            OptionsHelper.Wrap(new GuardianOptions { Reporter = "Recording" }),
            NullLogger<GuardianOrchestrator>.Instance);

        var result = await orchestrator.RunAsync("repo", "HEAD", null, null, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.Verdict.Should().Be(AnalysisVerdict.Skipped);
        result.Value.SkipReason.Should().Be("micro");
        reporter.Calls.Should().Be(1);
        await analyzer.DidNotReceive().AnalyzeAsync(Arg.Any<CommitDiff>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Invokes_analyzer_and_reporter_for_substantive_commit()
    {
        var diffProvider = Substitute.For<IGitDiffProvider>();
        var filter = Substitute.For<ICommitFilter>();
        var analyzer = Substitute.For<IClaudeAnalyzer>();
        var reporter = new RecordingReporter();

        var commit = CommitDiffFactory.Create(totalAdded: 30, totalRemoved: 5);
        diffProvider.GetCommitDiff("repo", "HEAD").Returns(Result<CommitDiff>.Success(commit));
        filter.GetSkipReason(commit).Returns((string?)null);

        var analysis = new AnalysisResult(
            commit,
            AnalysisVerdict.Analyzed,
            null,
            new List<SolidFinding> { new("SRP", "ok", "Looks fine") },
            new List<PatternSuggestion>(),
            "Solid commit",
            8,
            "raw");
        analyzer.AnalyzeAsync(commit, Arg.Any<CancellationToken>())
            .Returns(Result<AnalysisResult>.Success(analysis));

        var orchestrator = new GuardianOrchestrator(
            diffProvider,
            filter,
            analyzer,
            new IAnalysisReporter[] { reporter },
            OptionsHelper.Wrap(new GuardianOptions { Reporter = "Recording" }),
            NullLogger<GuardianOrchestrator>.Instance);

        var result = await orchestrator.RunAsync("repo", "HEAD", null, null, CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Value.OverallScore.Should().Be(8);
        reporter.Calls.Should().Be(1);
    }

    private sealed class RecordingReporter : IAnalysisReporter
    {
        public string Name => "Recording";

        public int Calls { get; private set; }

        public Task ReportAsync(AnalysisResult result, string? outputPath, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }
}
