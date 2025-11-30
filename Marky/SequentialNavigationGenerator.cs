using System.Text;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Marky;

/// <summary>
/// Represents a page in the site with its metadata for sequential navigation.
/// </summary>
public class PageInfo
{
    public required string FilePath { get; init; }
    public required string RelativePath { get; init; }
    public required string HtmlPath { get; init; }
    public string Title { get; set; } = string.Empty;
    public int Order { get; set; } = int.MaxValue;
    public Dictionary<string, object> Metadata { get; set; } = new();
}

/// <summary>
/// Generates previous/next navigation links for multi-page sites.
/// Supports ordering by file path or front matter metadata.
/// </summary>
public class SequentialNavigationGenerator
{
    private readonly string _previousText;
    private readonly string _nextText;
    private readonly string _orderBy;
    private List<PageInfo>? _cachedPages;
    private string? _cachedRootDirectory;

    /// <summary>
    /// Initializes a new instance of the SequentialNavigationGenerator.
    /// </summary>
    /// <param name="previousText">Custom text for previous link (default: "← Previous")</param>
    /// <param name="nextText">Custom text for next link (default: "Next →")</param>
    /// <param name="orderBy">Order pages by 'path', 'title', or 'order' (front matter). Default: 'path'</param>
    public SequentialNavigationGenerator(string previousText = "← Previous", string nextText = "Next →", string orderBy = "path")
    {
        _previousText = previousText;
        _nextText = nextText;
        _orderBy = orderBy.ToLowerInvariant();
    }

    /// <summary>
    /// Generates previous/next navigation HTML for a specific page.
    /// </summary>
    /// <param name="rootDirectory">The root directory containing all markdown files</param>
    /// <param name="currentFileRelativePath">The relative path of the current file being processed</param>
    /// <param name="currentFileDepth">The depth of the current file for relative path calculation</param>
    /// <returns>HTML string containing prev/next navigation, or empty string if no navigation needed</returns>
    public string GenerateNavigation(string rootDirectory, string currentFileRelativePath, int currentFileDepth)
    {
        // Get all pages in order
        var pages = GetOrderedPages(rootDirectory);
        
        if (pages.Count <= 1)
        {
            return string.Empty; // No navigation needed for single page
        }

        // Find current page index
        var currentHtmlPath = Path.ChangeExtension(currentFileRelativePath, ".html");
        var currentIndex = pages.FindIndex(p => p.HtmlPath == currentHtmlPath);

        if (currentIndex == -1)
        {
            return string.Empty; // Current page not found
        }

        var hasPrevious = currentIndex > 0;
        var hasNext = currentIndex < pages.Count - 1;

        if (!hasPrevious && !hasNext)
        {
            return string.Empty; // No navigation to show
        }

        var sb = new StringBuilder();
        sb.AppendLine("<nav class=\"page-navigation\">");
        sb.AppendLine("  <div class=\"nav-links\">");

        // Previous link
        if (hasPrevious)
        {
            var previousPage = pages[currentIndex - 1];
            var previousHref = GetRelativeHref(previousPage.HtmlPath, currentFileDepth);
            sb.AppendLine($"    <a href=\"{previousHref}\" class=\"nav-previous\" title=\"{EscapeHtml(previousPage.Title)}\">");
            sb.AppendLine($"      <span class=\"nav-text\">{_previousText}</span>");
            sb.AppendLine($"      <span class=\"nav-title\">{EscapeHtml(previousPage.Title)}</span>");
            sb.AppendLine("    </a>");
        }
        else
        {
            sb.AppendLine("    <span class=\"nav-previous nav-disabled\"></span>");
        }

        // Next link
        if (hasNext)
        {
            var nextPage = pages[currentIndex + 1];
            var nextHref = GetRelativeHref(nextPage.HtmlPath, currentFileDepth);
            sb.AppendLine($"    <a href=\"{nextHref}\" class=\"nav-next\" title=\"{EscapeHtml(nextPage.Title)}\">");
            sb.AppendLine($"      <span class=\"nav-text\">{_nextText}</span>");
            sb.AppendLine($"      <span class=\"nav-title\">{EscapeHtml(nextPage.Title)}</span>");
            sb.AppendLine("    </a>");
        }
        else
        {
            sb.AppendLine("    <span class=\"nav-next nav-disabled\"></span>");
        }

        sb.AppendLine("  </div>");
        sb.AppendLine("</nav>");

        return sb.ToString();
    }

    /// <summary>
    /// Gets the default CSS for prev/next navigation styling.
    /// </summary>
    public static string GetDefaultCss()
    {
        return @"
<style>
    .page-navigation {
        margin: 3rem 0 2rem 0;
        padding: 1.5rem 0;
        border-top: 1px solid #e0e0e0;
        border-bottom: 1px solid #e0e0e0;
    }
    .nav-links {
        display: flex;
        justify-content: space-between;
        gap: 1rem;
    }
    .nav-links a {
        display: flex;
        flex-direction: column;
        text-decoration: none;
        color: inherit;
        padding: 0.75rem 1rem;
        border: 1px solid #e0e0e0;
        border-radius: 4px;
        transition: all 0.2s ease;
        max-width: 45%;
    }
    .nav-links a:hover {
        border-color: #007bff;
        background-color: #f8f9fa;
        transform: translateY(-2px);
        box-shadow: 0 2px 8px rgba(0, 0, 0, 0.1);
    }
    .nav-previous {
        text-align: left;
    }
    .nav-next {
        text-align: right;
        margin-left: auto;
    }
    .nav-text {
        font-size: 0.875rem;
        color: #666;
        margin-bottom: 0.25rem;
        font-weight: 500;
    }
    .nav-title {
        font-size: 1rem;
        color: #333;
        font-weight: 600;
    }
    .nav-links a:hover .nav-text {
        color: #007bff;
    }
    .nav-links a:hover .nav-title {
        color: #0056b3;
    }
    .nav-disabled {
        width: 45%;
    }
    @media (max-width: 768px) {
        .nav-links {
            flex-direction: column;
        }
        .nav-links a, .nav-disabled {
            max-width: 100%;
            width: 100%;
        }
        .nav-next {
            margin-left: 0;
        }
    }
</style>";
    }

    /// <summary>
    /// Gets all pages in the site, ordered according to the orderBy setting.
    /// </summary>
    private List<PageInfo> GetOrderedPages(string rootDirectory)
    {
        // Use cached pages if available and root directory matches
        if (_cachedPages != null && _cachedRootDirectory == rootDirectory)
        {
            return _cachedPages;
        }

        var pages = new List<PageInfo>();
        var markdownFiles = Directory.GetFiles(rootDirectory, "*.md", SearchOption.AllDirectories)
            .OrderBy(f => f)
            .ToList();

        foreach (var file in markdownFiles)
        {
            var relativePath = Path.GetRelativePath(rootDirectory, file);
            var htmlPath = Path.ChangeExtension(relativePath, ".html");
            
            var pageInfo = new PageInfo
            {
                FilePath = file,
                RelativePath = relativePath,
                HtmlPath = htmlPath,
                Title = ExtractTitle(file),
                Order = int.MaxValue,
                Metadata = ExtractFrontMatter(file)
            };

            // Extract order from front matter if present
            if (pageInfo.Metadata.TryGetValue("order", out var orderValue))
            {
                if (orderValue is int intOrder)
                {
                    pageInfo.Order = intOrder;
                }
                else if (int.TryParse(orderValue?.ToString(), out var parsedOrder))
                {
                    pageInfo.Order = parsedOrder;
                }
            }

            // Override title from front matter if present
            if (pageInfo.Metadata.TryGetValue("title", out var titleValue))
            {
                pageInfo.Title = titleValue?.ToString() ?? pageInfo.Title;
            }

            pages.Add(pageInfo);
        }

        // Order pages based on orderBy setting
        pages = _orderBy switch
        {
            "order" => pages.OrderBy(p => p.Order).ThenBy(p => p.RelativePath).ToList(),
            "title" => pages.OrderBy(p => p.Title, StringComparer.OrdinalIgnoreCase).ToList(),
            _ => pages.OrderBy(p => p.RelativePath).ToList() // Default: by path
        };

        // Cache the results
        _cachedPages = pages;
        _cachedRootDirectory = rootDirectory;

        return pages;
    }

    /// <summary>
    /// Extracts the title from a markdown file (first H1 heading).
    /// </summary>
    private string ExtractTitle(string filePath)
    {
        try
        {
            foreach (var line in File.ReadLines(filePath).Take(50)) // Check first 50 lines
            {
                var trimmed = line.Trim();
                
                // Skip front matter
                if (trimmed == "---")
                {
                    continue;
                }
                
                if (trimmed.StartsWith("# "))
                {
                    return trimmed.Substring(2).Trim();
                }
            }
        }
        catch
        {
            // Fall through to default
        }

        return Path.GetFileNameWithoutExtension(filePath);
    }

    /// <summary>
    /// Extracts YAML front matter from a markdown file.
    /// </summary>
    private Dictionary<string, object> ExtractFrontMatter(string filePath)
    {
        try
        {
            var lines = SafeFileIO.ReadAllLines(filePath);
            
            if (lines.Length > 1 && lines[0].Trim() == "---")
            {
                var frontMatterLines = new List<string>();
                var i = 1;
                
                while (i < lines.Length && lines[i].Trim() != "---")
                {
                    frontMatterLines.Add(lines[i]);
                    i++;
                }

                if (i < lines.Length && lines[i].Trim() == "---")
                {
                    var yaml = string.Join("\n", frontMatterLines);
                    var deserializer = new DeserializerBuilder()
                        .WithNamingConvention(CamelCaseNamingConvention.Instance)
                        .Build();

                    return deserializer.Deserialize<Dictionary<string, object>>(yaml) 
                        ?? new Dictionary<string, object>();
                }
            }
        }
        catch
        {
            // Return empty dictionary on error
        }

        return new Dictionary<string, object>();
    }

    /// <summary>
    /// Calculates the relative href from the current file to the target file.
    /// </summary>
    private string GetRelativeHref(string targetHtmlPath, int currentFileDepth)
    {
        if (currentFileDepth == 0)
        {
            return "./" + targetHtmlPath.Replace('\\', '/');
        }

        var prefix = string.Concat(Enumerable.Repeat("../", currentFileDepth));
        return prefix + targetHtmlPath.Replace('\\', '/');
    }

    /// <summary>
    /// Escapes HTML special characters in text.
    /// </summary>
    private string EscapeHtml(string text)
    {
        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");
    }

    /// <summary>
    /// Clears the cached pages, forcing a rescan on next generation.
    /// Useful when pages are added, removed, or modified during watch mode.
    /// </summary>
    public void ClearCache()
    {
        _cachedPages = null;
        _cachedRootDirectory = null;
    }
}

