using System.Text;
using AiSolidGuardian.Models;

namespace AiSolidGuardian.Services;

/// <summary>Renders the analysis as a Markdown document, written to stdout or a file.</summary>
public sealed class MarkdownAnalysisReporter : IAnalysisReporter
{
    /// <inheritdoc />
    public string Name => "Markdown";

    /// <inheritdoc />
    public async Task ReportAsync(AnalysisResult result, string? outputPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);
        var markdown = RenderMarkdown(result);

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            await Console.Out.WriteAsync(markdown).ConfigureAwait(false);
        }
        else
        {
            await File.WriteAllTextAsync(outputPath, markdown, cancellationToken).ConfigureAwait(false);
        }
    }

    private static string RenderMarkdown(AnalysisResult result)
    {
        var commit = result.Commit;
        var builder = new StringBuilder();
        builder.Append("# AiSolidGuardian report — ").AppendLine(commit.ShortSha);
        builder.AppendLine();
        builder.Append("- **Author:** ").Append(commit.Author).Append(" <").Append(commit.AuthorEmail).AppendLine(">");
        builder.Append("- **Date:** ").AppendLine(commit.When.ToString("u"));
        builder.Append("- **Files:** ").Append(commit.Files.Count)
            .Append(" (+").Append(commit.TotalAdded).Append(" / -").Append(commit.TotalRemoved).AppendLine(")");
        builder.Append("- **Verdict:** ").AppendLine(result.Verdict.ToString());
        builder.AppendLine();

        if (result.Verdict == AnalysisVerdict.Skipped)
        {
            builder.Append("> Skipped: ").AppendLine(result.SkipReason);
            return builder.ToString();
        }

        builder.Append("**Overall score:** ").Append(result.OverallScore).AppendLine(" / 10");
        builder.AppendLine();
        builder.AppendLine("## Summary");
        builder.AppendLine(result.OverallSummary);
        builder.AppendLine();
        builder.AppendLine("## SOLID findings");
        builder.AppendLine("| Principle | Status | Details |");
        builder.AppendLine("| --- | --- | --- |");
        foreach (var finding in result.SolidFindings)
        {
            builder.Append("| ").Append(finding.Principle)
                .Append(" | ").Append(finding.Status)
                .Append(" | ").Append(EscapeCell(finding.Details))
                .AppendLine(" |");
        }

        if (result.PatternSuggestions.Count > 0)
        {
            builder.AppendLine();
            builder.AppendLine("## Pattern suggestions");
            foreach (var suggestion in result.PatternSuggestions)
            {
                builder.Append("### ").AppendLine(suggestion.Pattern);
                builder.AppendLine(suggestion.Rationale);
                if (!string.IsNullOrWhiteSpace(suggestion.Sketch))
                {
                    builder.AppendLine();
                    builder.AppendLine("```");
                    builder.AppendLine(suggestion.Sketch);
                    builder.AppendLine("```");
                }

                builder.AppendLine();
            }
        }

        return builder.ToString();
    }

    private static string EscapeCell(string value) =>
        value.Replace("|", "\\|").Replace("\n", " ").Replace("\r", string.Empty);
}
