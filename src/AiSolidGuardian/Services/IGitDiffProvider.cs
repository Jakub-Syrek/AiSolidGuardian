using AiSolidGuardian.Common;
using AiSolidGuardian.Models;

namespace AiSolidGuardian.Services;

/// <summary>Extracts commit metadata and a filtered unified diff from a git repository.</summary>
public interface IGitDiffProvider
{
    /// <summary>
    /// Loads the diff for the supplied commit, applying skip globs and the configured diff cap.
    /// </summary>
    /// <param name="repositoryPath">Path to the working tree or a directory inside it.</param>
    /// <param name="commitish">Commit SHA, ref name, or <c>HEAD</c>.</param>
    /// <returns>A success result containing the <see cref="CommitDiff"/>, or a failure with an error message.</returns>
    Result<CommitDiff> GetCommitDiff(string repositoryPath, string commitish);
}
