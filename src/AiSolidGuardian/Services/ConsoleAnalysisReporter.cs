using AiSolidGuardian.Models;
using Spectre.Console;

namespace AiSolidGuardian.Services;

/// <summary>Spectre.Console reporter that renders a colourful summary to stdout.</summary>
public sealed class ConsoleAnalysisReporter : IAnalysisReporter
{
    /// <inheritdoc />
    public string Name => "Console";

    /// <inheritdoc />
    public Task ReportAsync(AnalysisResult result, string? outputPath, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(result);

        var commit = result.Commit;
        AnsiConsole.Write(new Rule($"[bold]AiSolidGuardian[/] — [yellow]{commit.ShortSha}[/]").LeftJustified());

        var header = new Table()
            .Border(TableBorder.Rounded)
            .AddColumn(new TableColumn("Field"))
            .AddColumn(new TableColumn("Value"));
        header.AddRow("Author", $"{commit.Author} <{commit.AuthorEmail}>");
        header.AddRow("Date", commit.When.ToString("u"));
        header.AddRow("Files", commit.Files.Count.ToString());
        header.AddRow("Changes", $"+{commit.TotalAdded} / -{commit.TotalRemoved}");
        header.AddRow("Verdict", result.Verdict.ToString());
        AnsiConsole.Write(header);

        if (result.Verdict == AnalysisVerdict.Skipped)
        {
            AnsiConsole.MarkupLine($"[grey]Skipped:[/] {Markup.Escape(result.SkipReason ?? string.Empty)}");
            return Task.CompletedTask;
        }

        AnsiConsole.MarkupLine($"[bold]Score:[/] {RenderScore(result.OverallScore)} / 10");
        AnsiConsole.MarkupLine($"[bold]Summary:[/] {Markup.Escape(result.OverallSummary)}");
        AnsiConsole.WriteLine();

        var findingsTable = new Table().Border(TableBorder.Heavy);
        findingsTable.AddColumn("Principle");
        findingsTable.AddColumn("Status");
        findingsTable.AddColumn("Details");
        foreach (var finding in result.SolidFindings)
        {
            findingsTable.AddRow(
                $"[bold]{Markup.Escape(finding.Principle)}[/]",
                RenderStatus(finding.Status),
                Markup.Escape(finding.Details));
        }

        AnsiConsole.Write(new Rule("SOLID Findings").LeftJustified());
        AnsiConsole.Write(findingsTable);

        if (result.PatternSuggestions.Count > 0)
        {
            AnsiConsole.Write(new Rule("Pattern Suggestions").LeftJustified());
            foreach (var suggestion in result.PatternSuggestions)
            {
                var panel = new Panel(BuildSuggestionContent(suggestion))
                    .Header($"[bold blue]{Markup.Escape(suggestion.Pattern)}[/]")
                    .Border(BoxBorder.Rounded);
                AnsiConsole.Write(panel);
            }
        }

        return Task.CompletedTask;
    }

    private static string RenderScore(int score) => score switch
    {
        >= 9 => $"[bold green]{score}[/]",
        >= 7 => $"[green]{score}[/]",
        >= 5 => $"[yellow]{score}[/]",
        _ => $"[red]{score}[/]",
    };

    private static string RenderStatus(string status) => status.ToLowerInvariant() switch
    {
        "ok" => "[green]ok[/]",
        "warning" => "[yellow]warning[/]",
        "violation" => "[red]violation[/]",
        _ => Markup.Escape(status),
    };

    private static string BuildSuggestionContent(PatternSuggestion suggestion)
    {
        var content = new System.Text.StringBuilder();
        content.AppendLine(Markup.Escape(suggestion.Rationale));
        if (!string.IsNullOrWhiteSpace(suggestion.Sketch))
        {
            content.AppendLine();
            content.AppendLine("[grey]Sketch:[/]");
            content.AppendLine(Markup.Escape(suggestion.Sketch));
        }

        return content.ToString();
    }
}
