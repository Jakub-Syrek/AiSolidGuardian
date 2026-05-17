using AiSolidGuardian.Common;
using AiSolidGuardian.Models;

namespace AiSolidGuardian.Services;

/// <summary>Sends a commit diff to Claude and parses the structured review response.</summary>
public interface IClaudeAnalyzer
{
    /// <summary>
    /// Asks Claude to review the commit. Returns a populated <see cref="AnalysisResult"/>
    /// (with <see cref="AnalysisVerdict.Analyzed"/>) on success.
    /// </summary>
    /// <param name="commit">Commit diff to analyze.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<Result<AnalysisResult>> AnalyzeAsync(CommitDiff commit, CancellationToken cancellationToken);
}
