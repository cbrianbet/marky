using System;
using System.IO;

namespace Marky;

/// <summary>
/// Represents the parsed command-line arguments.
/// </summary>
public class CliArguments
{
    public string InputFile { get; init; } = string.Empty;
    public string OutputFile { get; init; } = string.Empty;
    public bool GenerateToc { get; init; }
    public bool Watch { get; init; }
    public string? Theme { get; init; }
    public bool CopyAssets { get; init; }
    public bool Serve { get; init; }
    public int Port { get; init; }
    public bool IsValid { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
    public bool PreserveLineBreaks { get; init; }
    public bool OfflineMode { get; init; }
    public bool EmbedAssets { get; init; }
    public bool AutoGenerateHeaderIds { get; init; } = false;
    public bool DisableReadingTime { get; set; }
    public int? WpmOverride { get; set; }
    public bool OpenExternalLinksInNewTab { get; init; } = true;
    public string? SchemaFile { get; init; }
    public bool StrictValidation { get; init; }
    public bool EnablePrevNext { get; init; } = true;
    public string PrevNextOrderBy { get; init; } = "path";
    public bool NumberHeadings { get; init; } = false;
    public int NumberHeadingsStartLevel { get; init; } = 1;
    public int NumberHeadingsDepth { get; init; } = 6;
    public string? NumberHeadingsFormat { get; init; }
    public bool AnchorLinks { get; init; }
}

/// <summary>
/// Parses command-line arguments for the Marky application.
/// </summary>
public static class CliParser
{
    /// <summary>
    /// Parses the command-line arguments array.
    /// </summary>
    /// <param name="args">The string array of arguments from Main.</param>
    /// <returns>A populated CliArguments object.</returns>
    public static CliArguments Parse(string[] args)
    {
        if (args.Length == 0)
        {
            return new CliArguments { IsValid = false, ErrorMessage = "No input file specified." };
        }

        string inputFile = args[0];
        string outputFile = string.Empty;
        bool generateToc = false;
        bool watch = false;
        string? theme = null;
        bool copyAssets = false;
        bool serve = false;
        int port = 8080;
        bool preserveLineBreaks = false;
        bool offlineMode = false;
        bool embedAssets = false;
        bool autoGenerateHeaderIds = false;
        bool DisableReadingTime = false;
        int? WpmOverride = null;
        bool openExternalLinksInNewTab = true;
        string? schemaFile = null;
        bool strictValidation = false;
        bool enablePrevNext = true;
        string prevNextOrderBy = "path";
        bool numberHeadings = false;
        int numberHeadingsStartLevel = 1;
        int numberHeadingsDepth = 6;
        string? numberHeadingsFormat = null;
        bool anchorLinks = false;

        if (!File.Exists(inputFile) && !Directory.Exists(inputFile))
        {
            return new CliArguments { IsValid = false, ErrorMessage = $"Input file or directory not found: {inputFile}" };
        }

        // Look for flags
        for (int i = 1; i < args.Length; i++)
        {
            if (args[i].Equals("--output", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                outputFile = args[i + 1];
                i++; // Skip the next argument since it's the output file path
            }
            else if (args[i].Equals("--toc", StringComparison.OrdinalIgnoreCase))
            {
                generateToc = true;
            }
            else if (args[i].Equals("--watch", StringComparison.OrdinalIgnoreCase))
            {
                watch = true;
            }
            else if (args[i].Equals("--theme", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                theme = args[i + 1];
                i++;
            }
            else if (args[i].Equals("--copy-assets", StringComparison.OrdinalIgnoreCase))
            {
                copyAssets = true;
            }
            else if (args[i].Equals("--serve", StringComparison.OrdinalIgnoreCase))
            {
                serve = true;
                watch = true; // Serve implies watch
            }
            else if (args[i].Equals("--port", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                if (int.TryParse(args[i + 1], out int parsedPort))
                {
                    port = parsedPort;
                    i++;
                }
                else
                {
                    return new CliArguments { IsValid = false, ErrorMessage = "Invalid port number." };
                }
            }
            else if (args[i].Equals("--preserve-line-breaks", StringComparison.OrdinalIgnoreCase))
            {
                preserveLineBreaks = true;
            }
            else if (args[i].Equals("--offline", StringComparison.OrdinalIgnoreCase))
            {
                offlineMode = true;
            }
            else if (args[i].Equals("--embed-assets", StringComparison.OrdinalIgnoreCase))
            {
                embedAssets = true;
            }
            else if (args[i].Equals("--auto-ids", StringComparison.OrdinalIgnoreCase))
            {
                autoGenerateHeaderIds = true;
            }
            else if (args[i].Equals("--no-auto-ids", StringComparison.OrdinalIgnoreCase))
            {
                autoGenerateHeaderIds = false;
            }
            else if (args[i].Equals("--no-reading-time", StringComparison.OrdinalIgnoreCase))
                DisableReadingTime = true;
            else if (args[i].Equals( "--wpm", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length && int.TryParse(args[i + 1], out var wpm))
            {
                WpmOverride = wpm;
                i++;
            }
            else if (args[i].Equals("--no-external-links", StringComparison.OrdinalIgnoreCase))
            {
                openExternalLinksInNewTab = false;
            }
            else if (args[i].Equals("--external-links", StringComparison.OrdinalIgnoreCase))
            {
                openExternalLinksInNewTab = true;
            }
            else if (args[i].Equals("--schema", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                schemaFile = args[i + 1];
                i++;
            }
            else if (args[i].Equals("--strict-validation", StringComparison.OrdinalIgnoreCase))
            {
                strictValidation = true;
            }
            else if (args[i].Equals("--no-prev-next", StringComparison.OrdinalIgnoreCase))
            {
                enablePrevNext = false;
            }
            else if (args[i].Equals("--order-by", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                prevNextOrderBy = args[i + 1];
                i++;
            }
            else if (args[i].Equals("--number-headings", StringComparison.OrdinalIgnoreCase))
            {
                numberHeadings = true;
            }
            else if (args[i].Equals("--heading-start-level", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                if (int.TryParse(args[i + 1], out int startLevel) && startLevel >= 1 && startLevel <= 6)
                {
                    numberHeadingsStartLevel = startLevel;
                    i++;
                }
                else
                {
                    return new CliArguments { IsValid = false, ErrorMessage = "Invalid heading start level. Must be 1-6." };
                }
            }
            else if (args[i].Equals("--heading-depth", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                if (int.TryParse(args[i + 1], out int depth) && depth >= 1 && depth <= 6)
                {
                    numberHeadingsDepth = depth;
                    i++;
                }
                else
                {
                    return new CliArguments { IsValid = false, ErrorMessage = "Invalid heading depth. Must be 1-6." };
                }
            }
            else if (args[i].Equals("--heading-format", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
            {
                numberHeadingsFormat = args[i + 1];
                i++;
            }
            else if (args[i].Equals("--anchor-links", StringComparison.OrdinalIgnoreCase))
            {
                anchorLinks = true;
            }
            else
            {
                
            }
        }

        // If no output file was specified, derive it from the input file.
        if (string.IsNullOrEmpty(outputFile))
        {
            if (Directory.Exists(inputFile))
            {
                outputFile = "dist";
            }
            else
            {
                outputFile = Path.ChangeExtension(inputFile, ".html");
            }
        }

        return new CliArguments
        {
            InputFile = inputFile,
            OutputFile = outputFile,
            GenerateToc = generateToc,
            Watch = watch,
            Theme = theme,
            CopyAssets = copyAssets,
            Serve = serve,
            Port = port,
            IsValid = true,
            PreserveLineBreaks = preserveLineBreaks,
            OfflineMode = offlineMode,
            EmbedAssets = embedAssets,
            AutoGenerateHeaderIds = autoGenerateHeaderIds,
            DisableReadingTime = DisableReadingTime,
            WpmOverride = WpmOverride,
            OpenExternalLinksInNewTab = openExternalLinksInNewTab,
            SchemaFile = schemaFile,
            StrictValidation = strictValidation,
            EnablePrevNext = enablePrevNext,
            PrevNextOrderBy = prevNextOrderBy,
            NumberHeadings = numberHeadings,
            NumberHeadingsStartLevel = numberHeadingsStartLevel,
            NumberHeadingsDepth = numberHeadingsDepth,
            NumberHeadingsFormat = numberHeadingsFormat,
            AnchorLinks = anchorLinks
        };
    }

    /// <summary>
    /// Prints the usage instructions for the application.
    /// </summary>
    public static void PrintUsage()
    {
        Console.WriteLine("Marky - A simple Markdown to HTML converter.");
        Console.WriteLine("Usage: dotnet run -- <input.md> [--output <output.html>] [--toc] [--watch] [--serve] [--port <port>] [--theme <theme_path>] [--copy-assets] [--preserve-line-breaks] [--offline] [--embed-assets] [--auto-ids|--no-auto-ids] [--no-reading-time] [--wpm <words_per_minute>] [--external-links|--no-external-links] [--schema <schema.yaml>] [--strict-validation] [--no-prev-next] [--order-by <path|title|order>] [--number-headings] [--heading-start-level <1-6>] [--heading-depth <1-6>] [--heading-format <format>] [--anchor-links]");
    }
}
