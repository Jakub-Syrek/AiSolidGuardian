using System.CommandLine;
using AiSolidGuardian.Models;
using AiSolidGuardian.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;

namespace AiSolidGuardian;

/// <summary>CLI entry point for AiSolidGuardian.</summary>
public static class Program
{
    /// <summary>Program entry point.</summary>
    /// <param name="args">Command line arguments.</param>
    /// <returns>Exit code: 0 on success, non-zero on failure.</returns>
    public static async Task<int> Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Information()
            .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        try
        {
            var rootCommand = BuildRootCommand();
            return await rootCommand.InvokeAsync(args).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "AiSolidGuardian terminated unexpectedly.");
            return 1;
        }
        finally
        {
            await Log.CloseAndFlushAsync().ConfigureAwait(false);
        }
    }

    private static RootCommand BuildRootCommand()
    {
        var root = new RootCommand(
            "AiSolidGuardian — professional SOLID & design-pattern reviewer for git commits, powered by the Claude API.");

        root.AddCommand(BuildAnalyzeCommand());
        return root;
    }

    private static Command BuildAnalyzeCommand()
    {
        var commitArgument = new Argument<string>(
            name: "commit",
            description: "Commit SHA, ref name, or HEAD.",
            getDefaultValue: () => "HEAD");

        var repoOption = new Option<string>(
            aliases: new[] { "--repo", "-r" },
            description: "Path to the git repository (defaults to the current directory).",
            getDefaultValue: () => Directory.GetCurrentDirectory());

        var reporterOption = new Option<string?>(
            aliases: new[] { "--format", "-f" },
            description: "Output format: Console (default), Markdown, or Json.");

        var outputOption = new Option<string?>(
            aliases: new[] { "--output", "-o" },
            description: "Write the report to this file (Markdown and Json only).");

        var configOption = new Option<string?>(
            aliases: new[] { "--config", "-c" },
            description: "Optional path to an appsettings JSON overlay.");

        var analyze = new Command(
            "analyze",
            "Analyze a single commit for SOLID adherence and design pattern opportunities.")
        {
            commitArgument,
            repoOption,
            reporterOption,
            outputOption,
            configOption,
        };

        analyze.SetHandler(async (string commit, string repo, string? reporter, string? output, string? configPath) =>
        {
            var exitCode = await RunAnalyzeAsync(commit, repo, reporter, output, configPath).ConfigureAwait(false);
            Environment.ExitCode = exitCode;
        }, commitArgument, repoOption, reporterOption, outputOption, configOption);

        return analyze;
    }

    private static async Task<int> RunAnalyzeAsync(
        string commit,
        string repositoryPath,
        string? reporter,
        string? output,
        string? configPath)
    {
        using var host = BuildHost(configPath);
        var orchestrator = host.Services.GetRequiredService<IGuardianOrchestrator>();
        var logger = host.Services.GetRequiredService<ILogger<IGuardianOrchestrator>>();

        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) =>
        {
            e.Cancel = true;
            cts.Cancel();
        };

        var result = await orchestrator.RunAsync(repositoryPath, commit, reporter, output, cts.Token)
            .ConfigureAwait(false);

        if (result.IsFailure)
        {
            logger.LogError("Analysis failed: {Error}", result.Error);
            return 2;
        }

        return 0;
    }

    private static IHost BuildHost(string? configPath)
    {
        return Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureAppConfiguration((_, configuration) =>
            {
                configuration
                    .SetBasePath(AppContext.BaseDirectory)
                    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);

                if (!string.IsNullOrWhiteSpace(configPath) && File.Exists(configPath))
                {
                    configuration.AddJsonFile(configPath, optional: true, reloadOnChange: false);
                }

                configuration.AddEnvironmentVariables(prefix: "AISG_");
            })
            .ConfigureServices((context, services) =>
            {
                services.AddOptions<GuardianOptions>()
                    .Bind(context.Configuration.GetSection(GuardianOptions.SectionName))
                    .ValidateOnStart();

                services.AddHttpClient<IClaudeAnalyzer, ClaudeAnalyzer>((sp, client) =>
                {
                    var guardian = sp.GetRequiredService<IOptions<GuardianOptions>>().Value;
                    client.Timeout = TimeSpan.FromSeconds(Math.Max(30, guardian.RequestTimeoutSeconds));
                });

                services.AddSingleton<ISystemPromptProvider, FileSystemPromptProvider>();
                services.AddSingleton<IGitDiffProvider, GitDiffProvider>();
                services.AddSingleton<ICommitFilter, MicroCommitFilter>();
                services.AddSingleton<IAnalysisReporter, ConsoleAnalysisReporter>();
                services.AddSingleton<IAnalysisReporter, MarkdownAnalysisReporter>();
                services.AddSingleton<IAnalysisReporter, JsonAnalysisReporter>();
                services.AddSingleton<IGuardianOrchestrator, GuardianOrchestrator>();
            })
            .Build();
    }
}
