namespace AiSolidGuardian.Models;

/// <summary>Outcome category emitted by the analyzer.</summary>
public enum AnalysisVerdict
{
    /// <summary>Commit was analyzed and the verdict is encoded inside.</summary>
    Analyzed,

    /// <summary>Commit was skipped because it qualified as a micro commit.</summary>
    Skipped
}

/// <summary>Full analysis output produced by the orchestrator.</summary>
/// <param name="Commit">The commit that was inspected.</param>
/// <param name="Verdict">Whether the commit was analyzed or skipped.</param>
/// <param name="SkipReason">Human-readable reason for a skip; null when analyzed.</param>
/// <param name="SolidFindings">Per-principle findings (S, O, L, I, D).</param>
/// <param name="PatternSuggestions">Suggested design patterns with rationale.</param>
/// <param name="OverallSummary">Free-form executive summary written by the model.</param>
/// <param name="OverallScore">Score 0..10 reflecting overall SOLID adherence (10 = perfect).</param>
/// <param name="RawModelOutput">Raw text returned by the model (useful for debugging).</param>
public sealed record AnalysisResult(
    CommitDiff Commit,
    AnalysisVerdict Verdict,
    string? SkipReason,
    IReadOnlyList<SolidFinding> SolidFindings,
    IReadOnlyList<PatternSuggestion> PatternSuggestions,
    string OverallSummary,
    int OverallScore,
    string RawModelOutput)
{
    /// <summary>Convenience factory for a skipped analysis.</summary>
    /// <param name="commit">The skipped commit.</param>
    /// <param name="reason">Reason for the skip.</param>
    public static AnalysisResult Skip(CommitDiff commit, string reason) => new(
        Commit: commit,
        Verdict: AnalysisVerdict.Skipped,
        SkipReason: reason,
        SolidFindings: Array.Empty<SolidFinding>(),
        PatternSuggestions: Array.Empty<PatternSuggestion>(),
        OverallSummary: string.Empty,
        OverallScore: 0,
        RawModelOutput: string.Empty);
}

/// <summary>Findings about adherence to one SOLID principle.</summary>
/// <param name="Principle">Principle identifier (SRP, OCP, LSP, ISP, DIP).</param>
/// <param name="Status">Status indicator (<c>ok</c>, <c>warning</c>, <c>violation</c>).</param>
/// <param name="Details">Explanation referencing concrete code locations when possible.</param>
public sealed record SolidFinding(
    string Principle,
    string Status,
    string Details);

/// <summary>A design pattern suggestion the reviewer believes would improve the commit.</summary>
/// <param name="Pattern">Pattern name (Factory, Strategy, Decorator, ...).</param>
/// <param name="Rationale">Why the pattern fits this change.</param>
/// <param name="Sketch">Short pseudocode or refactor sketch (may be empty).</param>
public sealed record PatternSuggestion(
    string Pattern,
    string Rationale,
    string Sketch);
