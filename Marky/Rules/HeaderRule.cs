using System.Text.RegularExpressions;
using Marky.Utils;

namespace Marky.Rules;

/// <summary>
/// A rule to convert Markdown headers (e.g., # Header 1) into HTML h tags.
/// Supports header levels 1 through 6.
/// Automatically generates slug IDs and adds anchor links when enabled.
/// </summary>
public class HeaderRule : IParseRule
{
    private readonly MarkdownConverter _converter;

    public HeaderRule(MarkdownConverter converter)
    {
        _converter = converter;
    }

    public string Apply(string markdown)
    {
        var match = Regex.Match(markdown, @"^(#{1,6})\s(.*)");
        if (match.Success)
        {
            var level = match.Groups[1].Length;
            var content = match.Groups[2].Value;
            var cleanContent = StripInlineMarkdown(content);
            
            string id;
            string anchorLink = string.Empty;
            
            if (_converter.AutoGenerateHeaderIds)
            {
                // Generate slug using SlugGenerator
                var baseSlug = SlugGenerator.Generate(cleanContent);
                
                // Ensure uniqueness by tracking used IDs
                id = SlugGenerator.GenerateUnique(baseSlug, _converter.UsedHeaderIds);
                _converter.UsedHeaderIds.Add(id);
                
                // Add anchor link HTML
                anchorLink = $" <a href=\"#{id}\" class=\"header-anchor\" aria-label=\"Anchor\">#</a>";
            }
            else
            {
                // Fallback to old behavior if auto-IDs are disabled
                id = GenerateId(cleanContent);
            }
            
            _converter.Headers.Add(new Header { Level = level, Text = cleanContent, Id = id });
            var processedContent = _converter.ApplyInlineRulesToContent(content);
            return $"<h{level} id=\"{id}\">{processedContent}{anchorLink}</h{level}>";
        }
        return markdown;
    }

    public static string StripInlineMarkdown(string text)
    {
        // This is a simplified stripper. A full one would be more complex.
        // Remove bold, italic, strikethrough
        text = Regex.Replace(text, @"(\*\*|__)(.*?)\1", "$2");
        text = Regex.Replace(text, @"(\*|_)(.*?)\1", "$2");
        text = Regex.Replace(text, @"~~(.*?)~~", "$1");
        // Remove highlight
        text = Regex.Replace(text, @"==(.+?)==", "$1");
        // Remove images
        text = Regex.Replace(text, @"!\[(.*?)\]\(.*?\)", "$1");
        // Remove links
        text = Regex.Replace(text, @"\[(.*?)\]\(.*?\)", "$1");
        // Remove inline code
        text = Regex.Replace(text, @"`(.+?)`", "$1");
        return text;
    }

    /// <summary>
    /// Legacy method for generating IDs. Kept for backward compatibility.
    /// New code should use SlugGenerator.Generate() instead.
    /// </summary>
    public static string GenerateId(string text)
    {
        var id = text.ToLower().Trim();
        id = Regex.Replace(id, @"\s+", "-");
        id = Regex.Replace(id, @"[^a-z0-9-]", "");
        return string.IsNullOrEmpty(id) ? "header" : id;
    }
}
