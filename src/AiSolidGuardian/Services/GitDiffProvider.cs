using System.Text;
using AiSolidGuardian.Common;
using AiSolidGuardian.Models;
using LibGit2Sharp;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiSolidGuardian.Services;

/// <summary>LibGit2Sharp-backed implementation of <see cref="IGitDiffProvider"/>.</summary>
public sealed class GitDiffProvider : IGitDiffProvider
{
    private readonly GuardianOptions _options;
    private readonly ILogger<GitDiffProvider> _logger;

    /// <summary>Creates a new <see cref="GitDiffProvider"/>.</summary>
    /// <param name="options">Guardian options (diff limits, skip globs).</param>
    /// <param name="logger">Logger.</param>
    public GitDiffProvider(IOptions<GuardianOptions> options, ILogger<GitDiffProvider> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(logger);
        _options = options.Value;
        _logger = logger;
    }

    /// <inheritdoc />
    public Result<CommitDiff> GetCommitDiff(string repositoryPath, string commitish)
    {
        if (string.IsNullOrWhiteSpace(repositoryPath))
        {
            return Result<CommitDiff>.Failure("Repository path must be provided.");
        }

        try
        {
            var resolvedRoot = Repository.Discover(repositoryPath);
            if (string.IsNullOrEmpty(resolvedRoot))
            {
                return Result<CommitDiff>.Failure($"No git repository found at or above '{repositoryPath}'.");
            }

            using var repo = new Repository(resolvedRoot);
            var commit = ResolveCommit(repo, commitish);
            if (commit is null)
            {
                return Result<CommitDiff>.Failure($"Commit '{commitish}' could not be resolved.");
            }

            return Result<CommitDiff>.Success(BuildDiff(repo, commit));
        }
        catch (LibGit2SharpException ex)
        {
            _logger.LogError(ex, "Git error while loading commit {Commitish}.", commitish);
            return Result<CommitDiff>.Failure($"Git error: {ex.Message}");
        }
    }

    private static Commit? ResolveCommit(Repository repo, string commitish)
    {
        try
        {
            return repo.Lookup<Commit>(commitish) ?? repo.Head.Tip;
        }
        catch (LibGit2SharpException)
        {
            return null;
        }
    }

    private CommitDiff BuildDiff(Repository repo, Commit commit)
    {
        var parent = commit.Parents.FirstOrDefault();
        var compareOptions = new CompareOptions { ContextLines = _options.Diff.ContextLines };

        var treeChanges = parent is null
            ? repo.Diff.Compare<TreeChanges>(null, commit.Tree)
            : repo.Diff.Compare<TreeChanges>(parent.Tree, commit.Tree);

        var skipGlobs = _options.MicroCommit.SkipFileGlobs.ToList();
        var keptPaths = new HashSet<string>(StringComparer.Ordinal);
        var fileChanges = new List<FileChange>();

        foreach (var change in treeChanges)
        {
            if (GlobMatcher.MatchesAny(change.Path, skipGlobs))
            {
                _logger.LogDebug("Skipping {Path} because it matches a skip glob.", change.Path);
                continue;
            }

            keptPaths.Add(change.Path);
        }

        var patch = parent is null
            ? repo.Diff.Compare<Patch>(null, commit.Tree, keptPaths, compareOptions: compareOptions)
            : repo.Diff.Compare<Patch>(parent.Tree, commit.Tree, keptPaths, compareOptions: compareOptions);

        var totalAdded = 0;
        var totalRemoved = 0;
        var diffText = new StringBuilder();

        foreach (var entry in patch)
        {
            fileChanges.Add(new FileChange(
                entry.Path,
                entry.Status.ToString(),
                entry.LinesAdded,
                entry.LinesDeleted));

            totalAdded += entry.LinesAdded;
            totalRemoved += entry.LinesDeleted;

            if (diffText.Length < _options.Diff.MaxBytes)
            {
                diffText.AppendLine(entry.Patch);
            }
        }

        var unified = diffText.ToString();
        if (unified.Length > _options.Diff.MaxBytes)
        {
            unified = unified[.._options.Diff.MaxBytes] + Environment.NewLine + "... (diff truncated)";
        }

        return new CommitDiff(
            Sha: commit.Sha,
            ShortSha: commit.Sha[..Math.Min(7, commit.Sha.Length)],
            Author: commit.Author.Name,
            AuthorEmail: commit.Author.Email,
            When: commit.Author.When,
            Message: commit.MessageShort + (string.IsNullOrWhiteSpace(commit.Message) ? string.Empty : "\n\n" + commit.Message),
            Files: fileChanges,
            UnifiedDiff: unified,
            TotalAdded: totalAdded,
            TotalRemoved: totalRemoved);
    }
}
