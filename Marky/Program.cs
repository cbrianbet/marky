using Marky.Utils;

namespace Marky;

public class Program
{
    public static async Task Main(string[] args)
    {
        await RunAsync(args, new CancellationTokenSource().Token);
    }

    public static async Task RunAsync(string[] args, CancellationToken cancellationToken = default)
    {
        var arguments = CliParser.Parse(args);

        if (!arguments.IsValid)
        {
            Console.WriteLine(arguments.ErrorMessage);
            CliParser.PrintUsage();
            return;
        }

        var markdownConverter = new MarkdownConverter();

        markdownConverter.PreserveLineBreaks = arguments.PreserveLineBreaks;
        markdownConverter.AutoGenerateHeaderIds = arguments.AutoGenerateHeaderIds;
        markdownConverter.EnableAnchorLinkCopy = arguments.AnchorLinks;
        markdownConverter.EnableReadingTime = !arguments.DisableReadingTime;
        markdownConverter.NumberHeadings = arguments.NumberHeadings;
        markdownConverter.NumberHeadingsStartLevel = arguments.NumberHeadingsStartLevel;
        markdownConverter.NumberHeadingsDepth = arguments.NumberHeadingsDepth;
        markdownConverter.NumberHeadingsFormat = arguments.NumberHeadingsFormat;
        
        // Set up metadata validation if schema file is provided
        if (!string.IsNullOrEmpty(arguments.SchemaFile))
        {
            var validator = MetadataValidator.FromSchemaFile(arguments.SchemaFile, arguments.StrictValidation);
            if (validator == null)
            {
                Console.WriteLine($"Warning: Could not load schema file '{arguments.SchemaFile}'. Validation will be skipped.");
            }
            else
            {
                markdownConverter.MetadataValidator = validator;
                markdownConverter.ThrowOnValidationError = arguments.StrictValidation;
            }
        }

        var outputDirectory = Path.GetDirectoryName(Path.GetFullPath(arguments.OutputFile)) ?? ".";
        var inputDirectory = Path.GetDirectoryName(Path.GetFullPath(arguments.InputFile)) ?? ".";
        
        if (arguments.CopyAssets)
        {
            markdownConverter.ConfigureImageRule(arguments.CopyAssets, inputDirectory, outputDirectory);
            markdownConverter.ConfigureVideoRule(arguments.CopyAssets, inputDirectory, outputDirectory);
        }
        if (arguments.WpmOverride.HasValue)
            markdownConverter.WordsPerMinute = arguments.WpmOverride.Value;
        
        // Configure link rule with external links setting
        markdownConverter.ConfigureLinkRule(rewriteMdLinks: false, openExternalLinksInNewTab: arguments.OpenExternalLinksInNewTab);

        // Initialize Asset Processing
        var assetManager = new AssetManager(outputDirectory, inputDirectory);
        var assetProcessor = new HtmlAssetProcessor(assetManager, arguments.EmbedAssets, arguments.OfflineMode);

        var themeManager = new ThemeManager();
        LoadedThemeInfo loadedThemeInfo;

        try
        {
            loadedThemeInfo = themeManager.LoadTheme(arguments.Theme);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading theme: {ex.Message}");
            return;
        }

        if (Directory.Exists(arguments.InputFile))
        {
            // Load metadata validator if schema file is provided
            MetadataValidator? siteValidator = null;
            if (!string.IsNullOrEmpty(arguments.SchemaFile))
            {
                siteValidator = MetadataValidator.FromSchemaFile(arguments.SchemaFile, arguments.StrictValidation);
                if (siteValidator == null)
                {
                    Console.WriteLine($"Warning: Could not load schema file '{arguments.SchemaFile}'. Validation will be skipped.");
                }
            }
            
            var siteBuilder = new SiteBuilder(
                arguments.InputFile, 
                arguments.OutputFile, 
                arguments.Theme, 
                arguments.CopyAssets, 
                arguments.PreserveLineBreaks,
                arguments.AutoGenerateHeaderIds,
                siteValidator,
                arguments.StrictValidation,
                enableBreadcrumbs: true,
                breadcrumbSeparator: "/",
                enablePrevNext: arguments.EnablePrevNext,
                prevNextOrderBy: arguments.PrevNextOrderBy,
                numberHeadings: arguments.NumberHeadings,
                numberHeadingsStartLevel: arguments.NumberHeadingsStartLevel,
                numberHeadingsDepth: arguments.NumberHeadingsDepth,
                numberHeadingsFormat: arguments.NumberHeadingsFormat,
                anchorLinks: arguments.AnchorLinks
            );
            
            try
            {
                // Initial Build
                // Enable LiveReload injection if we are serving
                siteBuilder.Build(enableLiveReload: arguments.Serve);

                PreviewServer? siteServer = null;
                if (arguments.Serve)
                {
                    var siteOutputDir = Path.GetFullPath(arguments.OutputFile);
                    siteServer = new PreviewServer(arguments.Port, siteOutputDir);
                    // For directory mode, we don't set single-page HTML, passing empty string makes it serve from disk
                    siteServer.UpdateHtml(string.Empty); 
                    _ = siteServer.StartAsync(cancellationToken);
                }

                if (arguments.Watch)
                {
                    var watchDir = Path.GetFullPath(arguments.InputFile);
                    using var watcher = new FileSystemWatcher(watchDir);
                    watcher.IncludeSubdirectories = true;
                    watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.DirectoryName;
                    // Filter is broad to catch all relevant changes (md, css, etc)
                    // But FileSystemWatcher filter is simple string. 
                    // We'll use *.* and filter in event or just rebuild on everything for now.
                    watcher.Filter = "*.*";

                    FileSystemEventHandler handler = (sender, e) =>
                    {
                        // Debounce could be added here but keeping it simple
                        Console.WriteLine($"Change detected in {e.Name}. Rebuilding site...");
                        try
                        {
                            // Give some time for file locks to release
                            Thread.Sleep(100);
                            siteBuilder.Build(enableLiveReload: arguments.Serve);
                            siteServer?.NotifyReload();
                        }
                        catch (Exception buildEx)
                        {
                            Console.WriteLine($"Build failed: {buildEx.Message}");
                        }
                    };

                    watcher.Changed += handler;
                    watcher.Created += handler;
                    watcher.Deleted += handler;
                    watcher.Renamed += (s, e) => handler(s, e);

                    watcher.EnableRaisingEvents = true;
                    Console.WriteLine($"Watching for changes in {watchDir}...");
                    
                    try
                    {
                        await Task.Delay(-1, cancellationToken);
                    }
                    catch (TaskCanceledException)
                    {
                        // Gracefully exit
                    }
                    finally
                    {
                        siteServer?.Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error building site: {ex.Message}");
            }
            return;
        }

        async Task<string> ConvertFileAsync()
        {
            try
            {
                var markdownContent = string.Join("\n", FileHandler.ReadAllLines(arguments.InputFile));
                var htmlBody = markdownConverter.Convert(markdownContent, arguments.GenerateToc, Path.GetFullPath(arguments.InputFile));
                var htmlBuilder = new HtmlBuilder();
                htmlBuilder.AppendBody(htmlBody);
                var initialHtml = htmlBuilder.ToString(markdownConverter.Metadata, loadedThemeInfo.Theme, loadedThemeInfo.ThemeDirectoryPath);
                
                // Process Assets
                var finalHtml = await assetProcessor.ProcessHtmlAsync(initialHtml);
                
                FileHandler.WriteAllText(arguments.OutputFile, finalHtml);
                Console.WriteLine($"Successfully converted '{arguments.InputFile}' to '{arguments.OutputFile}'.");
                return finalHtml;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error converting file: {ex.Message}");
                return string.Empty;
            }
        }

        // Initial conversion
        var currentHtml = await ConvertFileAsync();

        PreviewServer? server = null;
        if (arguments.Serve)
        {
            var serverOutputDir = Path.GetDirectoryName(Path.GetFullPath(arguments.OutputFile)) ?? ".";
            server = new PreviewServer(arguments.Port, serverOutputDir);
            server.UpdateHtml(currentHtml);
            // Start server without awaiting to let the main thread continue to the watcher
            _ = server.StartAsync(cancellationToken);
        }

        if (arguments.Watch)
        {
            var fileToWatch = Path.GetFullPath(arguments.InputFile);
            var directory = Path.GetDirectoryName(fileToWatch) ?? ".";
            var fileName = Path.GetFileName(fileToWatch);

            using var watcher = new FileSystemWatcher(directory);
            watcher.Filter = fileName;
            watcher.NotifyFilter = NotifyFilters.LastWrite;

            watcher.Changed += async (sender, e) =>
            {
                Console.WriteLine($"File changed: {e.Name}. Recompiling...");
                // Small delay to allow file write to complete
                Thread.Sleep(100);
                var newHtml = await ConvertFileAsync();
                server?.UpdateHtml(newHtml);
            };

            watcher.EnableRaisingEvents = true;

            Console.WriteLine($"Watching for changes in {fileToWatch}. Press [Ctrl+C] to exit.");
            try
            {
                await Task.Delay(-1, cancellationToken);
            }
            catch (TaskCanceledException)
            {
                // Gracefully exit
            }
            finally
            {
                server?.Dispose();
            }
        }
    }
}