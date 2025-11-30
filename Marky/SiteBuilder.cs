using Marky.Rules;
using Marky.Utils;

namespace Marky;

public class SiteBuilder
{
    private readonly string _inputDirectory;
    private readonly string _outputDirectory;
    private readonly string? _themeName;
    private readonly bool _copyAssets;
    private readonly bool _preserveLineBreaks;
    private readonly bool _autoGenerateHeaderIds;
    private readonly bool _enablePrevNext;
    private readonly string _prevNextOrderBy;
    private readonly bool _anchorLinks;
    private readonly ThemeManager _themeManager;
    private readonly NavigationGenerator _navGenerator;
    private readonly BreadcrumbGenerator _breadcrumbGenerator;
    private readonly MetadataValidator? _metadataValidator;
    private readonly bool _strictValidation;
    private readonly bool _enableBreadcrumbs;
    private readonly string _breadcrumbSeparator;
    private readonly SequentialNavigationGenerator _seqNavGenerator;
    private readonly bool _numberHeadings;
    private readonly int _numberHeadingsStartLevel;
    private readonly int _numberHeadingsDepth;
    private readonly string? _numberHeadingsFormat;

    public SiteBuilder(string inputDirectory, string outputDirectory, string? themeName, bool copyAssets, bool preserveLineBreaks, bool autoGenerateHeaderIds = false, MetadataValidator? metadataValidator = null, bool strictValidation = false, bool enableBreadcrumbs = true, string breadcrumbSeparator = "/", bool enablePrevNext = true, string prevNextOrderBy = "path", bool numberHeadings = false, int numberHeadingsStartLevel = 1, int numberHeadingsDepth = 6, string? numberHeadingsFormat = null, bool anchorLinks = false)
    {
        _inputDirectory = Path.GetFullPath(inputDirectory);
        _outputDirectory = Path.GetFullPath(outputDirectory);
        _themeName = themeName;
        _copyAssets = copyAssets;
        _preserveLineBreaks = preserveLineBreaks;
        _autoGenerateHeaderIds = autoGenerateHeaderIds;
        _enablePrevNext = enablePrevNext;
        _prevNextOrderBy = prevNextOrderBy;
        _anchorLinks = anchorLinks;
        _themeManager = new ThemeManager();
        _navGenerator = new NavigationGenerator();
        _breadcrumbGenerator = new BreadcrumbGenerator(breadcrumbSeparator);
        _metadataValidator = metadataValidator;
        _strictValidation = strictValidation;
        _enableBreadcrumbs = enableBreadcrumbs;
        _breadcrumbSeparator = breadcrumbSeparator;
        _seqNavGenerator = new SequentialNavigationGenerator(orderBy: _prevNextOrderBy);
        _numberHeadings = numberHeadings;
        _numberHeadingsStartLevel = numberHeadingsStartLevel;
        _numberHeadingsDepth = numberHeadingsDepth;
        _numberHeadingsFormat = numberHeadingsFormat;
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
        var pageInfos = new List<TagIndexGenerator.PageInfo>();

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
                var pageInfo = ConvertMarkdown(file, outputPath, loadedTheme, relativePath, enableLiveReload);
                if (pageInfo != null)
                {
                    pageInfos.Add(pageInfo);
                }
            }
            else if (_copyAssets)
            {
                File.Copy(file, outputPath, true);
            }
        }

        // Generate tag index pages and tag cloud
        if (pageInfos.Count > 0)
        {
            var tagCloudHtml = TagIndexGenerator.GenerateTagPages(
                pageInfos,
                _outputDirectory,
                _inputDirectory,
                loadedTheme,
                _navGenerator,
                _preserveLineBreaks,
                _autoGenerateHeaderIds,
                _metadataValidator,
                _strictValidation);

            // Add tag cloud to index page if it exists
            var indexHtmlPath = Path.Combine(_outputDirectory, "index.html");
            if (File.Exists(indexHtmlPath) && !string.IsNullOrEmpty(tagCloudHtml))
            {
                var indexHtml = File.ReadAllText(indexHtmlPath);
                // Insert tag cloud before closing main tag or at end of body
                if (indexHtml.Contains("</main>"))
                {
                    indexHtml = indexHtml.Replace("</main>", $"{tagCloudHtml}\n</main>");
                }
                else if (indexHtml.Contains("</body>"))
                {
                    indexHtml = indexHtml.Replace("</body>", $"{tagCloudHtml}\n</body>");
                }
                else
                {
                    // If no closing tags found, append at the end
                    indexHtml += tagCloudHtml;
                }
                File.WriteAllText(indexHtmlPath, indexHtml);
            }
        }
        
        Console.WriteLine("Site build complete.");
    }

    private TagIndexGenerator.PageInfo? ConvertMarkdown(string inputFile, string outputPath, LoadedThemeInfo themeInfo, string relativePath, bool enableLiveReload)
    {
        var converter = new MarkdownConverter();
        converter.PreserveLineBreaks = _preserveLineBreaks;
        converter.AutoGenerateHeaderIds = _autoGenerateHeaderIds;
        converter.NumberHeadings = _numberHeadings;
        converter.NumberHeadingsStartLevel = _numberHeadingsStartLevel;
        converter.NumberHeadingsDepth = _numberHeadingsDepth;
        converter.NumberHeadingsFormat = _numberHeadingsFormat;
        converter.EnableAnchorLinkCopy = _anchorLinks;
        converter.ConfigureLinkRule(rewriteMdLinks: true, openExternalLinksInNewTab: true); // Enable rewriting .md links to .html and external links in new tab
        
        // Set up metadata validation if validator is provided
        if (_metadataValidator != null)
        {
            converter.MetadataValidator = _metadataValidator;
            converter.ThrowOnValidationError = _strictValidation;
        }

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
        
        // Generate breadcrumb navigation if enabled
        var breadcrumbHtml = _enableBreadcrumbs 
            ? _breadcrumbGenerator.GenerateBreadcrumb(_inputDirectory, relativePath, converter.Metadata)
            : string.Empty;

        // Generate prev/next navigation if enabled
        var prevNextHtml = string.Empty;
        if (_enablePrevNext)
        {
            var fileDepth = relativePath.Split(Path.DirectorySeparatorChar).Length - 1;
            prevNextHtml = _seqNavGenerator.GenerateNavigation(_inputDirectory, relativePath, fileDepth);
        }

        var htmlBuilder = new HtmlBuilder();
        // We need to inject the sidebar. 
        // Since HtmlBuilder uses a template, let's wrap the body in a layout that includes the sidebar.
        // A better way might be to look for a {{sidebar}} placeholder in the template, 
        // or prepend it to the body if not found.
        
        // Let's assume a flexible template or prepend logic.
        // For now, we'll wrap the body and sidebar in a container div.
        
        var breadcrumbSection = !string.IsNullOrEmpty(breadcrumbHtml) ? $"    {breadcrumbHtml}\n" : string.Empty;
        var layout = $"\n<div class=\"site-container\">\n    {navHtml}\n    <main class=\"content\">\n{breadcrumbSection}        {htmlBody}\n        {prevNextHtml}\n    </main>\n</div>";

        // We also need to add some default CSS for the sidebar if the theme doesn't have it.
        // This is a bit hacky but effective for a default prototype.
        var defaultCss = @"\n<style>\n    .site-container { display: flex; }\n    .sidebar { width: 250px; border-right: 1px solid #eee; padding-right: 20px; margin-right: 20px; }\n    .sidebar ul { list-style: none; padding-left: 0; }\n    .sidebar li { margin-bottom: 5px; }\n    .sidebar a { text-decoration: none; color: #333; }\n    .sidebar a:hover { color: #007bff; }\n    .sidebar .active { font-weight: bold; color: #0056b3; }\n    .content { flex: 1; min-width: 0; }\n    .breadcrumb { margin-bottom: 1.5em; padding: 0.75em 0; font-size: 0.9em; color: #666; }\n    .breadcrumb ol { list-style: none; padding: 0; margin: 0; display: flex; flex-wrap: wrap; align-items: center; }\n    .breadcrumb li { display: inline; }\n    .breadcrumb a { color: #007bff; text-decoration: none; }\n    .breadcrumb a:hover { text-decoration: underline; }\n    .breadcrumb-separator { margin: 0 0.5em; color: #999; }\n    @media (max-width: 768px) { .site-container { flex-direction: column; } .sidebar { width: 100%; border-right: none; border-bottom: 1px solid #eee; } }\n</style>";
        
        // Add prev/next CSS if enabled
        var prevNextCss = _enablePrevNext ? SequentialNavigationGenerator.GetDefaultCss() : string.Empty;
        // Inject CSS into body content so it ends up in the page? 
        // Better to rely on HtmlBuilder to inject into head, but we don't have an easy API for that yet.
        // HtmlBuilder.AppendBody just appends.
        
        htmlBuilder.AppendBody(defaultCss + prevNextCss + layout);
        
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
        var htmlPath = Path.GetRelativePath(_outputDirectory, finalHtml).Replace('\\', '/');
        File.WriteAllText(finalHtml, htmlBuilder.ToString(converter.Metadata, themeInfo.Theme, themeInfo.ThemeDirectoryPath));

        // Extract page info for tag generation
        var tags = TagIndexGenerator.ExtractTags(converter.Metadata);
        var title = converter.Metadata.TryGetValue("title", out var titleValue) && titleValue is string titleStr
            ? titleStr
            : Path.GetFileNameWithoutExtension(inputFile);

        return new TagIndexGenerator.PageInfo
        {
            Title = title,
            RelativePath = relativePath,
            HtmlPath = htmlPath,
            Tags = tags
        };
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
