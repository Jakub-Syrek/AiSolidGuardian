using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AiSolidGuardian.Common;
using AiSolidGuardian.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace AiSolidGuardian.Services;

/// <summary>Calls the Claude Messages API and converts the response into an <see cref="AnalysisResult"/>.</summary>
public sealed class ClaudeAnalyzer : IClaudeAnalyzer
{
    private const string AnthropicVersion = "2023-06-01";
    private const string MessagesEndpoint = "https://api.anthropic.com/v1/messages";

    private readonly HttpClient _http;
    private readonly GuardianOptions _options;
    private readonly ILogger<ClaudeAnalyzer> _logger;
    private readonly string _systemPrompt;
    private readonly string _apiKey;

    /// <summary>Creates a new <see cref="ClaudeAnalyzer"/>.</summary>
    /// <param name="http">Injected <see cref="HttpClient"/> (from <c>IHttpClientFactory</c>).</param>
    /// <param name="options">Guardian options.</param>
    /// <param name="systemPromptProvider">Provides the cached system prompt text.</param>
    /// <param name="logger">Logger.</param>
    public ClaudeAnalyzer(
        HttpClient http,
        IOptions<GuardianOptions> options,
        ISystemPromptProvider systemPromptProvider,
        ILogger<ClaudeAnalyzer> logger)
    {
        ArgumentNullException.ThrowIfNull(http);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(systemPromptProvider);
        ArgumentNullException.ThrowIfNull(logger);

        _http = http;
        _options = options.Value;
        _logger = logger;
        _systemPrompt = systemPromptProvider.GetSystemPrompt();
        _apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")
                  ?? throw new InvalidOperationException(
                      "ANTHROPIC_API_KEY environment variable must be set.");
    }

    /// <inheritdoc />
    public async Task<Result<AnalysisResult>> AnalyzeAsync(CommitDiff commit, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(commit);

        try
        {
            using var request = BuildRequest(commit);
            using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(
                    "Claude API returned {Status}: {Body}",
                    (int)response.StatusCode,
                    body);
                return Result<AnalysisResult>.Failure(
                    $"Claude API call failed with HTTP {(int)response.StatusCode}: {response.ReasonPhrase}.");
            }

            return ParseResponse(commit, body);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "HTTP error contacting the Claude API.");
            return Result<AnalysisResult>.Failure($"Network error contacting Claude API: {ex.Message}");
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to parse Claude API response.");
            return Result<AnalysisResult>.Failure($"Failed to parse Claude response: {ex.Message}");
        }
    }

    private HttpRequestMessage BuildRequest(CommitDiff commit)
    {
        var userText = BuildUserPrompt(commit);

        var payload = new JsonObject
        {
            ["model"] = _options.Model,
            ["max_tokens"] = _options.MaxOutputTokens,
            ["system"] = new JsonArray
            {
                new JsonObject
                {
                    ["type"] = "text",
                    ["text"] = _systemPrompt,
                    ["cache_control"] = new JsonObject { ["type"] = "ephemeral" }
                }
            },
            ["messages"] = new JsonArray
            {
                new JsonObject
                {
                    ["role"] = "user",
                    ["content"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["type"] = "text",
                            ["text"] = userText
                        }
                    }
                }
            },
            ["temperature"] = _options.Temperature
        };

        var request = new HttpRequestMessage(HttpMethod.Post, MessagesEndpoint)
        {
            Content = JsonContent.Create(payload)
        };
        request.Headers.Add("x-api-key", _apiKey);
        request.Headers.Add("anthropic-version", AnthropicVersion);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        return request;
    }

    private static string BuildUserPrompt(CommitDiff commit)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Review the following git commit and respond ONLY with the JSON object described in the system prompt.");
        builder.AppendLine();
        builder.Append("Commit SHA: ").AppendLine(commit.ShortSha);
        builder.Append("Author: ").Append(commit.Author).Append(" <").Append(commit.AuthorEmail).AppendLine(">");
        builder.Append("Date: ").AppendLine(commit.When.ToString("u"));
        builder.AppendLine("Commit message:");
        builder.AppendLine("---");
        builder.AppendLine(commit.Message);
        builder.AppendLine("---");
        builder.AppendLine();
        builder.AppendLine("Files changed:");
        foreach (var file in commit.Files)
        {
            builder.Append("- ")
                .Append(file.Path)
                .Append(" (")
                .Append(file.ChangeKind)
                .Append(", +")
                .Append(file.LinesAdded)
                .Append("/-")
                .Append(file.LinesRemoved)
                .AppendLine(")");
        }

        builder.AppendLine();
        builder.AppendLine("Unified diff:");
        builder.AppendLine("```diff");
        builder.AppendLine(commit.UnifiedDiff);
        builder.AppendLine("```");
        return builder.ToString();
    }

    private static Result<AnalysisResult> ParseResponse(CommitDiff commit, string body)
    {
        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        if (!root.TryGetProperty("content", out var contentArray) ||
            contentArray.ValueKind != JsonValueKind.Array)
        {
            return Result<AnalysisResult>.Failure("Claude response missing 'content' array.");
        }

        var rawText = ExtractText(contentArray);
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return Result<AnalysisResult>.Failure("Claude response contained no text content.");
        }

        var json = ExtractJsonObject(rawText);
        var parsed = JsonNode.Parse(json) as JsonObject
            ?? throw new JsonException("Claude payload was not a JSON object.");

        var solidFindings = ParseFindings(parsed["solid_findings"] as JsonArray);
        var suggestions = ParseSuggestions(parsed["pattern_suggestions"] as JsonArray);
        var summary = parsed["summary"]?.GetValue<string>() ?? string.Empty;
        var score = parsed["overall_score"]?.GetValue<int>() ?? 0;

        var analysis = new AnalysisResult(
            Commit: commit,
            Verdict: AnalysisVerdict.Analyzed,
            SkipReason: null,
            SolidFindings: solidFindings,
            PatternSuggestions: suggestions,
            OverallSummary: summary,
            OverallScore: score,
            RawModelOutput: rawText);

        return Result<AnalysisResult>.Success(analysis);
    }

    private static string ExtractText(JsonElement contentArray)
    {
        var builder = new StringBuilder();
        foreach (var block in contentArray.EnumerateArray())
        {
            if (!block.TryGetProperty("type", out var typeElement))
            {
                continue;
            }

            if (typeElement.GetString() != "text")
            {
                continue;
            }

            if (block.TryGetProperty("text", out var textElement))
            {
                builder.Append(textElement.GetString());
            }
        }

        return builder.ToString();
    }

    private static string ExtractJsonObject(string text)
    {
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start < 0 || end <= start)
        {
            throw new JsonException("No JSON object found in Claude response.");
        }

        return text[start..(end + 1)];
    }

    private static IReadOnlyList<SolidFinding> ParseFindings(JsonArray? array)
    {
        if (array is null)
        {
            return Array.Empty<SolidFinding>();
        }

        var list = new List<SolidFinding>(array.Count);
        foreach (var node in array)
        {
            if (node is not JsonObject obj)
            {
                continue;
            }

            list.Add(new SolidFinding(
                Principle: obj["principle"]?.GetValue<string>() ?? "?",
                Status: obj["status"]?.GetValue<string>() ?? "ok",
                Details: obj["details"]?.GetValue<string>() ?? string.Empty));
        }

        return list;
    }

    private static IReadOnlyList<PatternSuggestion> ParseSuggestions(JsonArray? array)
    {
        if (array is null)
        {
            return Array.Empty<PatternSuggestion>();
        }

        var list = new List<PatternSuggestion>(array.Count);
        foreach (var node in array)
        {
            if (node is not JsonObject obj)
            {
                continue;
            }

            list.Add(new PatternSuggestion(
                Pattern: obj["pattern"]?.GetValue<string>() ?? "?",
                Rationale: obj["rationale"]?.GetValue<string>() ?? string.Empty,
                Sketch: obj["sketch"]?.GetValue<string>() ?? string.Empty));
        }

        return list;
    }
}

/// <summary>Provides the system prompt text injected into every analysis request.</summary>
public interface ISystemPromptProvider
{
    /// <summary>Returns the system prompt body.</summary>
    string GetSystemPrompt();
}

/// <summary>Loads the system prompt from <c>Prompts/SystemPrompt.md</c> next to the binary.</summary>
public sealed class FileSystemPromptProvider : ISystemPromptProvider
{
    private readonly string _prompt;

    /// <summary>Creates the provider and loads the prompt eagerly.</summary>
    public FileSystemPromptProvider()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Prompts", "SystemPrompt.md");
        _prompt = File.Exists(path)
            ? File.ReadAllText(path)
            : DefaultPrompt;
    }

    /// <inheritdoc />
    public string GetSystemPrompt() => _prompt;

    private const string DefaultPrompt = "You are AiSolidGuardian. Respond with the JSON object described in the user prompt.";
}
