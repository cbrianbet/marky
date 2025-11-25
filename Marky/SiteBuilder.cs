using Marky.Rules;

namespace Marky;

public class SiteBuilder
{
    private readonly string _inputDirectory;
    private readonly string _outputDirectory;
    private readonly string? _themeName;
    private readonly bool _copyAssets;
    private readonly bool _preserveLineBreaks;
    private readonly bool _autoGenerateHeaderIds;
    private readonly ThemeManager _themeManager;
    private readonly NavigationGenerator _navGenerator;

    public SiteBuilder(string inputDirectory, string outputDirectory, string? themeName, bool copyAssets, bool preserveLineBreaks, bool autoGenerateHeaderIds = false)
    {
        _inputDirectory = Path.GetFullPath(inputDirectory);
        _outputDirectory = Path.GetFullPath(outputDirectory);
        _themeName = themeName;
        _copyAssets = copyAssets;
        _preserveLineBreaks = preserveLineBreaks;
        _autoGenerateHeaderIds = autoGenerateHeaderIds;
        _themeManager = new ThemeManager();
        _navGenerator = new NavigationGenerator();
    }

    public void Build(bool enableLiveReload = false)
    {
        Console.WriteLine($"Building site from '{_inputDirectory}' to '{_outputDirectory}'...");

        if (Directory.Exists(_outputDirectory))
        {
            Directory.Delete(_outputDirectory, true);
        }
        Directory.CreateDirectory(_outputDirectory);

        var loadedTheme = _themeManager.LoadTheme(_themeName);

        // Copy Theme Assets
        CopyDirectory(loadedTheme.ThemeDirectoryPath, _outputDirectory, recursive: false, exclude: new[] { "template.html", "theme.json" });

        var allFiles = Directory.GetFiles(_inputDirectory, "*.*", SearchOption.AllDirectories);

        foreach (var file in allFiles)
        {
            var relativePath = Path.GetRelativePath(_inputDirectory, file);
            var outputPath = Path.Combine(_outputDirectory, relativePath);
            var outputDir = Path.GetDirectoryName(outputPath);

            if (outputDir != null)
            {
                Directory.CreateDirectory(outputDir);
            }

            if (file.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            {
                ConvertMarkdown(file, outputPath, loadedTheme, relativePath, enableLiveReload);
            }
            else if (_copyAssets)
            {
                File.Copy(file, outputPath, true);
            }
        }
        
        Console.WriteLine("Site build complete.");
    }

    private void ConvertMarkdown(string inputFile, string outputPath, LoadedThemeInfo themeInfo, string relativePath, bool enableLiveReload)
    {
        var converter = new MarkdownConverter();
        converter.PreserveLineBreaks = _preserveLineBreaks;
        converter.AutoGenerateHeaderIds = _autoGenerateHeaderIds;
        converter.ConfigureLinkRule(true); // Enable rewriting .md links to .html

        // Determine image assets path relative to this file
        var inputDir = Path.GetDirectoryName(inputFile);
        var outputDir = Path.GetDirectoryName(outputPath);
        if (_copyAssets && inputDir != null && outputDir != null)
        {
             converter.ConfigureImageRule(true, inputDir, outputDir);
             converter.ConfigureVideoRule(true, inputDir, outputDir);
        }

        var content = string.Join("\n", SafeFileIO.ReadAllLines(inputFile));
        var htmlBody = converter.Convert(content, generateToc: true); // Always generate TOC for site mode? Or make configurable.

        var navHtml = _navGenerator.GenerateNavigation(_inputDirectory, relativePath);

        var htmlBuilder = new HtmlBuilder();
        // We need to inject the sidebar. 
        // Since HtmlBuilder uses a template, let's wrap the body in a layout that includes the sidebar.
        // A better way might be to look for a {{sidebar}} placeholder in the template, 
        // or prepend it to the body if not found.
        
        // Let's assume a flexible template or prepend logic.
        // For now, we'll wrap the body and sidebar in a container div.
        
        var layout = $"\n<div class=\"site-container\">\n    {navHtml}\n    <main class=\"content\">\n        {htmlBody}\n    </main>\n</div>";

        // We also need to add some default CSS for the sidebar if the theme doesn't have it.
        // This is a bit hacky but effective for a default prototype.
        var defaultCss = @"\n<style>\n    .site-container { display: flex; }\n    .sidebar { width: 250px; border-right: 1px solid #eee; padding-right: 20px; margin-right: 20px; }\n    .sidebar ul { list-style: none; padding-left: 0; }\n    .sidebar li { margin-bottom: 5px; }\n    .sidebar a { text-decoration: none; color: #333; }\n    .sidebar a:hover { color: #007bff; }\n    .sidebar .active { font-weight: bold; color: #0056b3; }\n    .content { flex: 1; min-width: 0; }\n    @media (max-width: 768px) { .site-container { flex-direction: column; } .sidebar { width: 100%; border-right: none; border-bottom: 1px solid #eee; } }\n</style>";
        // Inject CSS into body content so it ends up in the page? 
        // Better to rely on HtmlBuilder to inject into head, but we don't have an easy API for that yet.
        // HtmlBuilder.AppendBody just appends.
        
        htmlBuilder.AppendBody(defaultCss + layout);
        
        if (enableLiveReload)
        {
            var script = @" 
<script>
    (function() {
        const evtSource = new EventSource('/live-reload');
        evtSource.onmessage = function(event) {
            if (event.data === 'reload') {
                window.location.reload();
            }
        };
        evtSource.onerror = function() {
            // Optional: handle reconnection logic if needed
        };
    })();
</script>";
             htmlBuilder.AppendBody(script);
        }

        var finalHtml = Path.ChangeExtension(outputPath, ".html");
        File.WriteAllText(finalHtml, htmlBuilder.ToString(converter.Metadata, themeInfo.Theme, themeInfo.ThemeDirectoryPath));
    }

    private static void CopyDirectory(string sourceDir, string destinationDir, bool recursive, string[]? exclude = null)
    {
        var dir = new DirectoryInfo(sourceDir);
        if (!dir.Exists) throw new DirectoryNotFoundException($"Source directory not found: {dir.FullName}");

        Directory.CreateDirectory(destinationDir);

        foreach (FileInfo file in dir.GetFiles())
        {
            if (exclude != null && exclude.Contains(file.Name)) continue;
            string targetFilePath = Path.Combine(destinationDir, file.Name);
            file.CopyTo(targetFilePath, true);
        }

        if (recursive)
        {
            foreach (DirectoryInfo subDir in dir.GetDirectories())
            {
                string newDestinationDir = Path.Combine(destinationDir, subDir.Name);
                CopyDirectory(subDir.FullName, newDestinationDir, true, exclude);
            }
        }
    }
}
