using System.Text.RegularExpressions;

namespace AiSolidGuardian.Services;

/// <summary>Minimal glob matcher supporting <c>**</c>, <c>*</c>, and <c>?</c> against forward-slash paths.</summary>
public static class GlobMatcher
{
    private static readonly Dictionary<string, Regex> Cache = new(StringComparer.Ordinal);
    private static readonly object Lock = new();

    /// <summary>Returns true when <paramref name="path"/> matches any of the supplied glob patterns.</summary>
    /// <param name="path">Path to test (any separator).</param>
    /// <param name="patterns">Glob patterns; empty collection matches nothing.</param>
    public static bool MatchesAny(string path, IEnumerable<string> patterns)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(patterns);

        var normalized = path.Replace('\\', '/');
        foreach (var pattern in patterns)
        {
            if (Matches(normalized, pattern))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Matches(string path, string pattern)
    {
        if (string.IsNullOrEmpty(pattern))
        {
            return false;
        }

        var regex = GetOrBuild(pattern);
        return regex.IsMatch(path);
    }

    private static Regex GetOrBuild(string pattern)
    {
        lock (Lock)
        {
            if (Cache.TryGetValue(pattern, out var cached))
            {
                return cached;
            }

            var compiled = new Regex(ToRegex(pattern), RegexOptions.Compiled | RegexOptions.IgnoreCase);
            Cache[pattern] = compiled;
            return compiled;
        }
    }

    private static string ToRegex(string pattern)
    {
        var builder = new System.Text.StringBuilder();
        builder.Append('^');

        for (var i = 0; i < pattern.Length; i++)
        {
            var c = pattern[i];
            switch (c)
            {
                case '*':
                    if (i + 1 < pattern.Length && pattern[i + 1] == '*')
                    {
                        // "**/" matches zero or more path segments (e.g. matches both
                        // "package-lock.json" and "nested/package-lock.json").
                        if (i + 2 < pattern.Length && pattern[i + 2] == '/')
                        {
                            builder.Append("(?:.*/)?");
                            i += 2;
                        }
                        else
                        {
                            builder.Append(".*");
                            i++;
                        }
                    }
                    else
                    {
                        builder.Append("[^/]*");
                    }

                    break;
                case '?':
                    builder.Append("[^/]");
                    break;
                case '.':
                case '(':
                case ')':
                case '+':
                case '|':
                case '^':
                case '$':
                case '{':
                case '}':
                case '[':
                case ']':
                case '\\':
                    builder.Append('\\').Append(c);
                    break;
                default:
                    builder.Append(c);
                    break;
            }
        }

        builder.Append('$');
        return builder.ToString();
    }
}
