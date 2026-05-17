using System.Text.Json;
using AiSolidGuardian.Models;

namespace AiSolidGuardian.Services;

/// <summary>Writes the analysis as pretty-printed JSON to stdout or a file.</summary>
public sealed class JsonAnalysisReporter : IAnalysisReporter
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    /// <inheritdoc />
    public string Name => "Json";

    /// <inheritdoc />
    public async Task ReportAsync(AnalysisResult result, string? outputPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);
        var payload = new
        {
            commit = new
            {
                sha = result.Commit.Sha,
                short_sha = result.Commit.ShortSha,
                author = result.Commit.Author,
                email = result.Commit.AuthorEmail,
                when = result.Commit.When,
                message = result.Commit.Message,
                total_added = result.Commit.TotalAdded,
                total_removed = result.Commit.TotalRemoved,
                files = result.Commit.Files,
            },
            verdict = result.Verdict.ToString(),
            skip_reason = result.SkipReason,
            overall_score = result.OverallScore,
            summary = result.OverallSummary,
            solid_findings = result.SolidFindings,
            pattern_suggestions = result.PatternSuggestions,
        };

        var json = JsonSerializer.Serialize(payload, SerializerOptions);
        if (string.IsNullOrWhiteSpace(outputPath))
        {
            await Console.Out.WriteAsync(json).ConfigureAwait(false);
        }
        else
        {
            await File.WriteAllTextAsync(outputPath, json, cancellationToken).ConfigureAwait(false);
        }
    }
}
