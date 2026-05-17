using AiSolidGuardian.Models;
using Microsoft.Extensions.Options;

namespace AiSolidGuardian.Services;

/// <summary>Default <see cref="ICommitFilter"/> implementation honoring <see cref="MicroCommitOptions"/>.</summary>
public sealed class MicroCommitFilter : ICommitFilter
{
    private readonly MicroCommitOptions _options;

    /// <summary>Creates a new <see cref="MicroCommitFilter"/>.</summary>
    /// <param name="options">Guardian options containing micro-commit thresholds.</param>
    public MicroCommitFilter(IOptions<GuardianOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options.Value.MicroCommit;
    }

    /// <inheritdoc />
    public string? GetSkipReason(CommitDiff commit)
    {
        ArgumentNullException.ThrowIfNull(commit);

        if (commit.Files.Count == 0)
        {
            return "No reviewable files after applying skip globs.";
        }

        if (commit.Files.All(IsDocOnly))
        {
            return "Only documentation files were modified.";
        }

        var totalChanges = commit.TotalAdded + commit.TotalRemoved;
        if (totalChanges < _options.MinChangedLines)
        {
            return $"Changed lines ({totalChanges}) below threshold ({_options.MinChangedLines}).";
        }

        if (_options.IgnoreWhitespaceOnly && IsWhitespaceOnly(commit.UnifiedDiff))
        {
            return "Diff contains only whitespace changes.";
        }

        return null;
    }

    private bool IsDocOnly(FileChange change)
    {
        var extension = Path.GetExtension(change.Path);
        return _options.DocOnlyExtensions
            .Any(e => string.Equals(e, extension, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsWhitespaceOnly(string diff)
    {
        if (string.IsNullOrEmpty(diff))
        {
            return true;
        }

        foreach (var rawLine in diff.Split('\n'))
        {
            if (rawLine.Length == 0)
            {
                continue;
            }

            var prefix = rawLine[0];
            if (prefix != '+' && prefix != '-')
            {
                continue;
            }

            if (rawLine.StartsWith("+++", StringComparison.Ordinal) ||
                rawLine.StartsWith("---", StringComparison.Ordinal))
            {
                continue;
            }

            var payload = rawLine[1..].Trim();
            if (payload.Length > 0)
            {
                return false;
            }
        }

        return true;
    }
}
