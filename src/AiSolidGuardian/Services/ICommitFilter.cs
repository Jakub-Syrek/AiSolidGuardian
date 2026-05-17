using AiSolidGuardian.Models;

namespace AiSolidGuardian.Services;

/// <summary>Decides whether a commit is worth sending to Claude.</summary>
public interface ICommitFilter
{
    /// <summary>
    /// Inspects the diff and returns a skip reason if the commit qualifies as a micro commit.
    /// </summary>
    /// <param name="commit">Diff payload to inspect.</param>
    /// <returns>Skip reason, or null when the commit should be analyzed.</returns>
    string? GetSkipReason(CommitDiff commit);
}
