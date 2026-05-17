using AiSolidGuardian.Common;
using AiSolidGuardian.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiSolidGuardian.Services;

/// <summary>Default <see cref="IGuardianOrchestrator"/> implementation.</summary>
public sealed class GuardianOrchestrator : IGuardianOrchestrator
{
    private readonly IGitDiffProvider _diffProvider;
    private readonly ICommitFilter _filter;
    private readonly IClaudeAnalyzer _analyzer;
    private readonly IReadOnlyDictionary<string, IAnalysisReporter> _reporters;
    private readonly GuardianOptions _options;
    private readonly ILogger<GuardianOrchestrator> _logger;

    /// <summary>Creates a new orchestrator.</summary>
    /// <param name="diffProvider">Git diff provider.</param>
    /// <param name="filter">Micro-commit filter.</param>
    /// <param name="analyzer">Claude analyzer.</param>
    /// <param name="reporters">All registered reporters.</param>
    /// <param name="options">Guardian options.</param>
    /// <param name="logger">Logger.</param>
    public GuardianOrchestrator(
        IGitDiffProvider diffProvider,
        ICommitFilter filter,
        IClaudeAnalyzer analyzer,
        IEnumerable<IAnalysisReporter> reporters,
        IOptions<GuardianOptions> options,
        ILogger<GuardianOrchestrator> logger)
    {
        ArgumentNullException.ThrowIfNull(diffProvider);
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(analyzer);
        ArgumentNullException.ThrowIfNull(reporters);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);

        _diffProvider = diffProvider;
        _filter = filter;
        _analyzer = analyzer;
        _reporters = reporters.ToDictionary(r => r.Name, StringComparer.OrdinalIgnoreCase);
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Result<AnalysisResult>> RunAsync(
        string repositoryPath,
        string commitish,
        string? reporterOverride,
        string? outputPath,
        CancellationToken cancellationToken)
    {
        var diffResult = _diffProvider.GetCommitDiff(repositoryPath, commitish);
        if (diffResult.IsFailure)
        {
            return Result<AnalysisResult>.Failure(diffResult.Error!);
        }

        var commit = diffResult.Value;
        var reporter = ResolveReporter(reporterOverride);
        var skipReason = _filter.GetSkipReason(commit);

        if (skipReason is not null)
        {
            _logger.LogInformation(
                "Commit {Sha} skipped: {Reason}",
                commit.ShortSha,
                skipReason);
            var skipped = AnalysisResult.Skip(commit, skipReason);
            await reporter.ReportAsync(skipped, outputPath, cancellationToken).ConfigureAwait(false);
            return Result<AnalysisResult>.Success(skipped);
        }

        _logger.LogInformation("Analyzing commit {Sha} via {Model}.", commit.ShortSha, _options.Model);
        var analysisResult = await _analyzer.AnalyzeAsync(commit, cancellationToken).ConfigureAwait(false);
        if (analysisResult.IsFailure)
        {
            return Result<AnalysisResult>.Failure(analysisResult.Error!);
        }

        await reporter.ReportAsync(analysisResult.Value, outputPath, cancellationToken).ConfigureAwait(false);
        return analysisResult;
    }

    private IAnalysisReporter ResolveReporter(string? reporterOverride)
    {
        var name = reporterOverride ?? _options.Reporter;
        if (_reporters.TryGetValue(name, out var reporter))
        {
            return reporter;
        }

        _logger.LogWarning(
            "Reporter '{Reporter}' not registered; falling back to Console.",
            name);
        return _reporters["Console"];
    }
}
