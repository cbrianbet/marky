using System.Net;
using System.Text;
using Marky.Utils;

namespace Marky;

/// <summary>
/// Generates tag index pages and tag clouds from markdown files.
/// Extracts tags from front matter and creates navigation pages for each tag.
/// </summary>
public class TagIndexGenerator
{
    /// <summary>
    /// Represents a page with its metadata and tags.
    /// </summary>
    public class PageInfo
    {
        public required string Title { get; set; }
        public required string RelativePath { get; set; }
        public required string HtmlPath { get; set; }
        public List<string> Tags { get; set; } = new();
    }

    /// <summary>
    /// Generates tag index pages and returns tag cloud HTML.
    /// </summary>
    /// <param name="pages">List of pages with their metadata and tags.</param>
    /// <param name="outputDirectory">Output directory for the site.</param>
    /// <param name="inputDirectory">Input directory for calculating relative paths.</param>
    /// <param name="themeInfo">Theme information for generating pages.</param>
    /// <param name="navGenerator">Navigation generator for consistent navigation.</param>
    /// <param name="preserveLineBreaks">Whether to preserve line breaks in markdown.</param>
    /// <param name="autoGenerateHeaderIds">Whether to auto-generate header IDs.</param>
    /// <param name="metadataValidator">Optional metadata validator.</param>
    /// <param name="strictValidation">Whether to use strict validation.</param>
    /// <returns>HTML string for the tag cloud.</returns>
    public static string GenerateTagPages(
        List<PageInfo> pages,
        string outputDirectory,
        string inputDirectory,
        LoadedThemeInfo themeInfo,
        NavigationGenerator navGenerator,
        bool preserveLineBreaks = false,
        bool autoGenerateHeaderIds = false,
        MetadataValidator? metadataValidator = null,
        bool strictValidation = false)
    {
        // Extract all tags and count frequencies
        var tagFrequency = new Dictionary<string, int>();
        var tagToPages = new Dictionary<string, List<PageInfo>>();

        foreach (var page in pages)
        {
            foreach (var tag in page.Tags)
            {
                if (string.IsNullOrWhiteSpace(tag))
                    continue;

                var normalizedTag = tag.Trim();
                
                if (!tagFrequency.ContainsKey(normalizedTag))
                {
                    tagFrequency[normalizedTag] = 0;
                    tagToPages[normalizedTag] = new List<PageInfo>();
                }

                tagFrequency[normalizedTag]++;
                tagToPages[normalizedTag].Add(page);
            }
        }

        // Generate tag index pages
        var tagsDirectory = Path.Combine(outputDirectory, "tags");
        if (!Directory.Exists(tagsDirectory))
        {
            Directory.CreateDirectory(tagsDirectory);
        }

        foreach (var tagEntry in tagToPages)
        {
            var tag = tagEntry.Key;
            var tagPages = tagEntry.Value;
            var tagSlug = SlugGenerator.Generate(tag);
            var tagIndexPath = Path.Combine(tagsDirectory, $"{tagSlug}.html");

            var tagIndexHtml = GenerateTagIndexPage(
                tag,
                tagPages,
                inputDirectory,
                themeInfo,
                navGenerator,
                preserveLineBreaks,
                autoGenerateHeaderIds,
                metadataValidator,
                strictValidation);

            File.WriteAllText(tagIndexPath, tagIndexHtml);
        }

        // Generate tag cloud HTML
        return GenerateTagCloud(tagFrequency, outputDirectory);
    }

    /// <summary>
    /// Generates HTML for a tag index page listing all pages with a specific tag.
    /// </summary>
    private static string GenerateTagIndexPage(
        string tag,
        List<PageInfo> pages,
        string inputDirectory,
        LoadedThemeInfo themeInfo,
        NavigationGenerator navGenerator,
        bool preserveLineBreaks,
        bool autoGenerateHeaderIds,
        MetadataValidator? metadataValidator,
        bool strictValidation)
    {
        var htmlBuilder = new HtmlBuilder();
        var bodyBuilder = new StringBuilder();

        bodyBuilder.AppendLine($"<h1>Pages tagged: {System.Net.WebUtility.HtmlEncode(tag)}</h1>");
        bodyBuilder.AppendLine("<ul>");

        foreach (var page in pages.OrderBy(p => p.Title))
        {
            // Calculate relative path from tags directory to the page
            var tagsDirDepth = 1; // tags/ is one level deep
            var prefix = string.Concat(Enumerable.Repeat("../", tagsDirDepth));
            var pageLink = prefix + page.HtmlPath;

            bodyBuilder.AppendLine($"  <li><a href=\"{HtmlEncoder.EncodeAttribute(pageLink)}\">{WebUtility.HtmlEncode(page.Title)}</a></li>");
        }

        bodyBuilder.AppendLine("</ul>");

        // Generate navigation (using a dummy relative path for tags)
        var navHtml = navGenerator.GenerateNavigation(inputDirectory, "tags/dummy.md");

        var layout = $"\n<div class=\"site-container\">\n    {navHtml}\n    <main class=\"content\">\n        {bodyBuilder}\n    </main>\n</div>";

        var defaultCss = @"\n<style>\n    .site-container { display: flex; }\n    .sidebar { width: 250px; border-right: 1px solid #eee; padding-right: 20px; margin-right: 20px; }\n    .sidebar ul { list-style: none; padding-left: 0; }\n    .sidebar li { margin-bottom: 5px; }\n    .sidebar a { text-decoration: none; color: #333; }\n    .sidebar a:hover { color: #007bff; }\n    .sidebar .active { font-weight: bold; color: #0056b3; }\n    .content { flex: 1; min-width: 0; }\n    @media (max-width: 768px) { .site-container { flex-direction: column; } .sidebar { width: 100%; border-right: none; border-bottom: 1px solid #eee; } }\n</style>";

        htmlBuilder.AppendBody(defaultCss + layout);

        var metadata = new Dictionary<string, object>
        {
            ["title"] = $"Pages tagged: {tag}"
        };

        return htmlBuilder.ToString(metadata, themeInfo.Theme, themeInfo.ThemeDirectoryPath);
    }

    /// <summary>
    /// Generates HTML for a tag cloud with weighted tag sizes based on frequency.
    /// </summary>
    private static string GenerateTagCloud(Dictionary<string, int> tagFrequency, string outputDirectory)
    {
        if (tagFrequency.Count == 0)
        {
            return string.Empty;
        }

        var maxFrequency = tagFrequency.Values.Max();
        var minFrequency = tagFrequency.Values.Min();
        var frequencyRange = maxFrequency - minFrequency;

        // If all tags have the same frequency, use a base size
        var baseSize = 14; // base font size in pixels
        var sizeRange = 10; // range of font sizes (14px to 24px)

        var cloudBuilder = new StringBuilder();
        
        // Add CSS for tag cloud
        cloudBuilder.AppendLine("<style>");
        cloudBuilder.AppendLine("  .tag-cloud { margin: 2em 0; padding: 1em; border: 1px solid #e0e0e0; border-radius: 4px; background-color: #f9f9f9; }");
        cloudBuilder.AppendLine("  .tag-cloud a { text-decoration: none; color: #333; transition: color 0.2s ease; }");
        cloudBuilder.AppendLine("  .tag-cloud a:hover { color: #007bff; text-decoration: underline; }");
        cloudBuilder.AppendLine("</style>");
        
        cloudBuilder.AppendLine("<div class=\"tag-cloud\">");
        cloudBuilder.AppendLine("  <h2>Tags</h2>");

        // Sort tags alphabetically for consistent display
        foreach (var tagEntry in tagFrequency.OrderBy(t => t.Key))
        {
            var tag = tagEntry.Key;
            var frequency = tagEntry.Value;
            var tagSlug = SlugGenerator.Generate(tag);
            var tagLink = $"tags/{tagSlug}.html";

            // Calculate font size based on frequency
            double fontSize;
            if (frequencyRange == 0)
            {
                fontSize = baseSize;
            }
            else
            {
                var normalizedFrequency = (double)(frequency - minFrequency) / frequencyRange;
                fontSize = baseSize + (normalizedFrequency * sizeRange);
            }

            cloudBuilder.AppendLine($"  <a href=\"{HtmlEncoder.EncodeAttribute(tagLink)}\" style=\"font-size: {fontSize}px; margin: 0.2em; display: inline-block;\">{WebUtility.HtmlEncode(tag)}</a>");
        }

        cloudBuilder.AppendLine("</div>");

        return cloudBuilder.ToString();
    }

    /// <summary>
    /// Extracts tags from metadata dictionary.
    /// </summary>
    /// <param name="metadata">Metadata dictionary from front matter.</param>
    /// <returns>List of tag strings.</returns>
    public static List<string> ExtractTags(Dictionary<string, object> metadata)
    {
        var tags = new List<string>();

        if (metadata.TryGetValue("tags", out var tagsValue))
        {
            // Handle various collection types that YAML might produce
            if (tagsValue is System.Collections.IEnumerable enumerable && !(tagsValue is string))
            {
                foreach (var tag in enumerable)
                {
                    if (tag != null)
                    {
                        var tagString = tag.ToString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(tagString))
                        {
                            tags.Add(tagString);
                        }
                    }
                }
            }
            else if (tagsValue is string tagString)
            {
                // Handle single tag as string
                if (!string.IsNullOrWhiteSpace(tagString))
                {
                    tags.Add(tagString.Trim());
                }
            }
        }

        return tags;
    }
}

