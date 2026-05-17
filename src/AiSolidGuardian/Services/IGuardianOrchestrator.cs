using AiSolidGuardian.Common;
using AiSolidGuardian.Models;

namespace AiSolidGuardian.Services;

/// <summary>High-level workflow composer that drives every analysis run.</summary>
public interface IGuardianOrchestrator
{
    /// <summary>
    /// Loads the commit, applies the micro-commit filter, optionally calls Claude,
    /// and dispatches the result to the configured reporter.
    /// </summary>
    /// <param name="repositoryPath">Path to the repository (or a directory inside it).</param>
    /// <param name="commitish">Commit SHA / ref / <c>HEAD</c>.</param>
    /// <param name="reporterOverride">Optional reporter name overriding the configured default.</param>
    /// <param name="outputPath">Optional output file path for reporters that support it.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<Result<AnalysisResult>> RunAsync(
        string repositoryPath,
        string commitish,
        string? reporterOverride,
        string? outputPath,
        CancellationToken cancellationToken);
}
