using AiSolidGuardian.Models;

namespace AiSolidGuardian.Tests.TestHelpers;

/// <summary>Builders that produce <see cref="CommitDiff"/> instances for tests.</summary>
internal static class CommitDiffFactory
{
    /// <summary>Builds a <see cref="CommitDiff"/> with sensible defaults.</summary>
    public static CommitDiff Create(
        IReadOnlyList<FileChange>? files = null,
        string? unifiedDiff = null,
        int? totalAdded = null,
        int? totalRemoved = null,
        string message = "feat(sample): demonstrate behaviour")
    {
        var fileList = files ?? new List<FileChange>
        {
            new("src/Foo.cs", "Modified", 12, 3),
        };

        var added = totalAdded ?? fileList.Sum(static f => f.LinesAdded);
        var removed = totalRemoved ?? fileList.Sum(static f => f.LinesRemoved);

        return new CommitDiff(
            Sha: "0123456789abcdef0123456789abcdef01234567",
            ShortSha: "0123456",
            Author: "Jakub Syrek",
            AuthorEmail: "jakubvonsyrek@gmail.com",
            When: new DateTimeOffset(2026, 5, 17, 12, 0, 0, TimeSpan.Zero),
            Message: message,
            Files: fileList,
            UnifiedDiff: unifiedDiff ?? string.Join('\n', new[]
            {
                "diff --git a/src/Foo.cs b/src/Foo.cs",
                "--- a/src/Foo.cs",
                "+++ b/src/Foo.cs",
                "@@ -1,3 +1,5 @@",
                " public class Foo",
                " {",
                "+    private readonly IBar _bar;",
                "+    public Foo(IBar bar) => _bar = bar;",
                " }",
            }),
            TotalAdded: added,
            TotalRemoved: removed);
    }
}
