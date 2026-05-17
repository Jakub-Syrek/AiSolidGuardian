namespace AiSolidGuardian.Models;

/// <summary>Captured diff payload for a single commit.</summary>
/// <param name="Sha">Full commit SHA.</param>
/// <param name="ShortSha">Abbreviated SHA (first 7 chars).</param>
/// <param name="Author">Commit author name.</param>
/// <param name="AuthorEmail">Commit author email.</param>
/// <param name="When">Commit timestamp.</param>
/// <param name="Message">Full commit message.</param>
/// <param name="Files">Per-file change summary.</param>
/// <param name="UnifiedDiff">Combined unified diff text (already filtered and truncated).</param>
/// <param name="TotalAdded">Total added lines across the filtered file set.</param>
/// <param name="TotalRemoved">Total removed lines across the filtered file set.</param>
public sealed record CommitDiff(
    string Sha,
    string ShortSha,
    string Author,
    string AuthorEmail,
    DateTimeOffset When,
    string Message,
    IReadOnlyList<FileChange> Files,
    string UnifiedDiff,
    int TotalAdded,
    int TotalRemoved);

/// <summary>Single file's contribution to a commit's diff.</summary>
/// <param name="Path">Relative file path within the repository.</param>
/// <param name="ChangeKind">Type of change (Added, Modified, Deleted, Renamed, ...).</param>
/// <param name="LinesAdded">Number of lines added.</param>
/// <param name="LinesRemoved">Number of lines removed.</param>
public sealed record FileChange(
    string Path,
    string ChangeKind,
    int LinesAdded,
    int LinesRemoved);
