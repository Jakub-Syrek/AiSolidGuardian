using AiSolidGuardian.Models;

namespace AiSolidGuardian.Services;

/// <summary>Renders an <see cref="AnalysisResult"/> to a user-facing surface (console, file, etc.).</summary>
public interface IAnalysisReporter
{
    /// <summary>Stable name used to select a reporter from configuration.</summary>
    string Name { get; }

    /// <summary>Renders the supplied result.</summary>
    /// <param name="result">Analysis result to render.</param>
    /// <param name="outputPath">Optional output file path (null for stdout).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ReportAsync(AnalysisResult result, string? outputPath, CancellationToken cancellationToken);
}
