using System.Text;
using System.Web;
using Marky.Utils;

namespace Marky;

/// <summary>
/// Generates breadcrumb navigation based on file path or directory hierarchy.
/// Supports custom labels via front matter and Schema.org markup for SEO.
/// </summary>
public class BreadcrumbGenerator
{
    private readonly string _separator;

    /// <summary>
    /// Initializes a new instance of the BreadcrumbGenerator with a custom separator.
    /// </summary>
    /// <param name="separator">The separator to use between breadcrumb items. Defaults to "/".</param>
    public BreadcrumbGenerator(string separator = "/")
    {
        _separator = separator;
    }

    /// <summary>
    /// Generates breadcrumb navigation HTML based on the file path hierarchy.
    /// </summary>
    /// <param name="rootDirectory">The root directory of the site.</param>
    /// <param name="currentFileRelativePath">The relative path of the current file.</param>
    /// <param name="metadata">Optional metadata dictionary containing custom breadcrumb labels.</param>
    /// <param name="includeSchemaOrg">Whether to include Schema.org markup for SEO. Defaults to true.</param>
    /// <returns>HTML string containing the breadcrumb navigation.</returns>
    public string GenerateBreadcrumb(
        string rootDirectory, 
        string currentFileRelativePath, 
        Dictionary<string, object>? metadata = null,
        bool includeSchemaOrg = true)
    {
        if (string.IsNullOrWhiteSpace(currentFileRelativePath))
        {
            return string.Empty;
        }

        // Parse the path to get breadcrumb items
        var breadcrumbItems = ParsePathToBreadcrumbs(rootDirectory, currentFileRelativePath, metadata);

        if (breadcrumbItems.Count == 0)
        {
            return string.Empty;
        }

        // Generate the HTML
        return GenerateBreadcrumbHtml(breadcrumbItems, includeSchemaOrg);
    }

    /// <summary>
    /// Parses the file path into a list of breadcrumb items.
    /// </summary>
    private List<BreadcrumbItem> ParsePathToBreadcrumbs(
        string rootDirectory, 
        string currentFileRelativePath,
        Dictionary<string, object>? metadata)
    {
        var items = new List<BreadcrumbItem>();
        
        // Calculate depth for relative links
        var pathSegments = currentFileRelativePath.Split(new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar }, StringSplitOptions.RemoveEmptyEntries);
        var depth = pathSegments.Length - 1;
        var homePrefix = depth > 0 ? string.Concat(Enumerable.Repeat("../", depth)) : "./";
        
        // Add home/root as first item
        items.Add(new BreadcrumbItem
        {
            Label = GetCustomLabel(metadata, "breadcrumb_home") ?? "Home",
            Url = homePrefix + "index.html",
            Position = 1
        });

        // Split the path into segments (reuse pathSegments from depth calculation)
        var pathParts = pathSegments;
        var currentPath = string.Empty;
        var position = 2;

        for (int i = 0; i < pathParts.Length; i++)
        {
            var part = pathParts[i];
            
            if (string.IsNullOrWhiteSpace(part))
            {
                continue;
            }

            var isLastItem = (i == pathParts.Length - 1);
            var isFile = part.EndsWith(".md", StringComparison.OrdinalIgnoreCase) || 
                         part.EndsWith(".html", StringComparison.OrdinalIgnoreCase);

            // Build the current path
            currentPath = string.IsNullOrEmpty(currentPath) ? part : Path.Combine(currentPath, part);

            // Skip the current file itself (last item) unless it's configured to show
            if (isLastItem && isFile)
            {
                // Check if we should include current page in breadcrumb
                var includeCurrentPage = GetCustomBoolean(metadata, "breadcrumb_include_current", false);
                if (!includeCurrentPage)
                {
                    continue;
                }
            }

            // Get custom label if available
            string label;
            if (isLastItem && metadata != null)
            {
                // For current page, check for custom breadcrumb label or fall back to title
                label = GetCustomLabel(metadata, "breadcrumb_label") 
                    ?? GetCustomLabel(metadata, "title") 
                    ?? GetDefaultLabel(part, isFile);
            }
            else
            {
                // For parent directories, try to read their index file for custom labels
                label = GetDirectoryLabel(rootDirectory, currentPath) ?? GetDefaultLabel(part, isFile);
            }

            // Generate URL
            string? url = null;
            if (!isLastItem || GetCustomBoolean(metadata, "breadcrumb_include_current", false))
            {
                if (isFile)
                {
                    // Calculate relative path to the file
                    var prefix = depth > 0 ? string.Concat(Enumerable.Repeat("../", depth)) : "./";
                    url = prefix + Path.ChangeExtension(currentPath, ".html");
                }
                else
                {
                    // For directories, link to index.html
                    var prefix = depth > 0 ? string.Concat(Enumerable.Repeat("../", depth)) : "./";
                    url = prefix + currentPath + "/index.html";
                }
            }

            items.Add(new BreadcrumbItem
            {
                Label = label,
                Url = url,
                Position = position++
            });
        }

        return items;
    }

    /// <summary>
    /// Gets a custom label from metadata, if available.
    /// </summary>
    private string? GetCustomLabel(Dictionary<string, object>? metadata, string key)
    {
        if (metadata == null || !metadata.TryGetValue(key, out var value))
        {
            return null;
        }

        return value?.ToString();
    }

    /// <summary>
    /// Gets a custom boolean value from metadata, with a default fallback.
    /// </summary>
    private bool GetCustomBoolean(Dictionary<string, object>? metadata, string key, bool defaultValue)
    {
        if (metadata == null || !metadata.TryGetValue(key, out var value))
        {
            return defaultValue;
        }

        if (value is bool boolValue)
        {
            return boolValue;
        }

        if (bool.TryParse(value?.ToString(), out var parsedValue))
        {
            return parsedValue;
        }

        return defaultValue;
    }

    /// <summary>
    /// Gets the default label for a path segment.
    /// </summary>
    private string GetDefaultLabel(string segment, bool isFile)
    {
        if (isFile)
        {
            // Remove file extension and convert to readable format
            segment = Path.GetFileNameWithoutExtension(segment);
        }

        // Convert kebab-case or snake_case to Title Case
        segment = segment.Replace("-", " ").Replace("_", " ");
        
        // Capitalize first letter of each word
        return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(segment.ToLower());
    }

    /// <summary>
    /// Attempts to get a custom label for a directory by reading its index.md file.
    /// </summary>
    private string? GetDirectoryLabel(string rootDirectory, string relativePath)
    {
        try
        {
            // Check if the path is a directory
            var fullPath = Path.Combine(rootDirectory, relativePath);
            
            if (!Directory.Exists(fullPath))
            {
                return null;
            }

            // Look for index.md in the directory
            var indexPath = Path.Combine(fullPath, "index.md");
            
            if (!File.Exists(indexPath))
            {
                return null;
            }

            // Try to extract title from front matter
            var lines = File.ReadLines(indexPath).Take(20).ToList(); // Only read first 20 lines
            
            if (lines.Count > 1 && lines[0].Trim() == "---")
            {
                string? breadcrumbLabel = null;
                string? title = null;
                
                var i = 1;
                while (i < lines.Count && lines[i].Trim() != "---")
                {
                    var line = lines[i];
                    
                    if (line.StartsWith("breadcrumb_label:", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = line.Split(new[] { ':' }, 2);
                        if (parts.Length == 2)
                        {
                            breadcrumbLabel = parts[1].Trim().Trim('"', '\'');
                        }
                    }
                    else if (line.StartsWith("title:", StringComparison.OrdinalIgnoreCase))
                    {
                        var parts = line.Split(new[] { ':' }, 2);
                        if (parts.Length == 2)
                        {
                            title = parts[1].Trim().Trim('"', '\'');
                        }
                    }
                    i++;
                }
                
                // Prefer breadcrumb_label over title
                if (!string.IsNullOrEmpty(breadcrumbLabel))
                {
                    return breadcrumbLabel;
                }
                if (!string.IsNullOrEmpty(title))
                {
                    return title;
                }
            }

            // Try to find first H1 heading
            foreach (var line in lines)
            {
                if (line.StartsWith("# "))
                {
                    return line.Substring(2).Trim();
                }
            }
        }
        catch
        {
            // Silently fail if we can't read the directory
        }

        return null;
    }

    /// <summary>
    /// Generates the HTML for the breadcrumb navigation.
    /// </summary>
    private string GenerateBreadcrumbHtml(List<BreadcrumbItem> items, bool includeSchemaOrg)
    {
        var sb = new StringBuilder();

        // Start breadcrumb nav with Schema.org markup if enabled
        if (includeSchemaOrg)
        {
            sb.AppendLine("<nav aria-label=\"Breadcrumb\" class=\"breadcrumb\">");
            sb.AppendLine("  <ol itemscope itemtype=\"https://schema.org/BreadcrumbList\">");
        }
        else
        {
            sb.AppendLine("<nav aria-label=\"Breadcrumb\" class=\"breadcrumb\">");
            sb.AppendLine("  <ol>");
        }

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            var isLastItem = (i == items.Count - 1);

            if (includeSchemaOrg)
            {
                sb.Append("    <li itemprop=\"itemListElement\" itemscope itemtype=\"https://schema.org/ListItem\">");
            }
            else
            {
                sb.Append("    <li>");
            }

            if (!string.IsNullOrEmpty(item.Url))
            {
                if (includeSchemaOrg)
                {
                    sb.Append($"<a itemprop=\"item\" href=\"{HttpUtility.HtmlEncode(item.Url)}\">");
                    sb.Append($"<span itemprop=\"name\">{HttpUtility.HtmlEncode(item.Label)}</span>");
                    sb.Append("</a>");
                    sb.Append($"<meta itemprop=\"position\" content=\"{item.Position}\" />");
                }
                else
                {
                    sb.Append($"<a href=\"{HttpUtility.HtmlEncode(item.Url)}\">{HttpUtility.HtmlEncode(item.Label)}</a>");
                }
            }
            else
            {
                // Current page or item without URL
                if (includeSchemaOrg)
                {
                    sb.Append($"<span itemprop=\"name\">{HttpUtility.HtmlEncode(item.Label)}</span>");
                    sb.Append($"<meta itemprop=\"position\" content=\"{item.Position}\" />");
                }
                else
                {
                    sb.Append($"<span>{HttpUtility.HtmlEncode(item.Label)}</span>");
                }
            }

            sb.Append("</li>");

            // Add separator (except for last item)
            if (!isLastItem)
            {
                sb.Append($" <span class=\"breadcrumb-separator\" aria-hidden=\"true\">{HttpUtility.HtmlEncode(_separator)}</span> ");
            }

            sb.AppendLine();
        }

        sb.AppendLine("  </ol>");
        sb.AppendLine("</nav>");

        return sb.ToString();
    }

    /// <summary>
    /// Represents a single breadcrumb item.
    /// </summary>
    private class BreadcrumbItem
    {
        public required string Label { get; set; }
        public string? Url { get; set; }
        public int Position { get; set; }
    }
}

