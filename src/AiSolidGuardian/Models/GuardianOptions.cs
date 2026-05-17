namespace AiSolidGuardian.Models;

/// <summary>Strongly typed configuration for the guardian, bound from appsettings + env vars.</summary>
public sealed class GuardianOptions
{
    /// <summary>Top-level configuration section name.</summary>
    public const string SectionName = "Guardian";

    /// <summary>Claude model identifier (e.g. <c>claude-sonnet-4-6</c>).</summary>
    public string Model { get; set; } = "claude-sonnet-4-6";

    /// <summary>Maximum output tokens the model may produce per analysis call.</summary>
    public int MaxOutputTokens { get; set; } = 4096;

    /// <summary>Sampling temperature. Lower values produce more deterministic reviews.</summary>
    public double Temperature { get; set; } = 0.2d;

    /// <summary>HTTP request timeout in seconds for the Claude API call.</summary>
    public int RequestTimeoutSeconds { get; set; } = 120;

    /// <summary>Output reporter to use (<c>Console</c>, <c>Markdown</c>, <c>Json</c>).</summary>
    public string Reporter { get; set; } = "Console";

    /// <summary>Thresholds and patterns used to detect micro commits.</summary>
    public MicroCommitOptions MicroCommit { get; set; } = new();

    /// <summary>Diff extraction settings.</summary>
    public DiffOptions Diff { get; set; } = new();
}

/// <summary>Settings for skipping commits that are too small to warrant analysis.</summary>
public sealed class MicroCommitOptions
{
    /// <summary>Minimum total added+removed lines required to trigger analysis.</summary>
    public int MinChangedLines { get; set; } = 10;

    /// <summary>When true, commits whose diff contains only whitespace changes are skipped.</summary>
    public bool IgnoreWhitespaceOnly { get; set; } = true;

    /// <summary>File glob patterns ignored when computing changed lines.</summary>
    public IList<string> SkipFileGlobs { get; set; } = new List<string>();

    /// <summary>File extensions treated as documentation only; commits touching only these are skipped.</summary>
    public IList<string> DocOnlyExtensions { get; set; } = new List<string>();
}

/// <summary>Diff extraction settings.</summary>
public sealed class DiffOptions
{
    /// <summary>Hard cap on the diff size (bytes) sent to the model.</summary>
    public int MaxBytes { get; set; } = 120_000;

    /// <summary>Number of context lines included around each hunk.</summary>
    public int ContextLines { get; set; } = 3;
}
