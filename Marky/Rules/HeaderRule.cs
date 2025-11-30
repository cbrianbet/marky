using System.Net;
using System.Text.RegularExpressions;
using Marky.Utils;

namespace Marky.Rules;

/// <summary>
/// A rule to convert Markdown headers (e.g., # Header 1) into HTML h tags.
/// Supports header levels 1 through 6.
/// Automatically generates slug IDs and adds anchor links when enabled.
/// Supports attribute lists in `{...}` either on the same line as the header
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
        var newlineIndex = markdown.IndexOfAny(new[] { '\r', '\n' });
        string firstLine;
        string rest = string.Empty;

        if (newlineIndex >= 0)
        {
            var lines = Regex.Split(markdown, "\r\n|\r|\n", RegexOptions.None);
            firstLine = lines.Length > 0 ? lines[0] : markdown;
            if (lines.Length > 1)
            {
                rest = string.Join("\n", lines.Skip(1));
            }
        }
        else
        {
            firstLine = markdown;
        }

        var match = Regex.Match(firstLine, @"^(#{1,6})\s(.*)$");
        if (!match.Success)
            return markdown;

        var level = match.Groups[1].Length;
        var content = match.Groups[2].Value;

        // Detect same-line trailing attribute list e.g. "# Heading {#id .cls}"
        AttributeList attrs = new AttributeList();
        var trailingAttrMatch = Regex.Match(content, @"\s*(\{.*\})\s*$");
        if (trailingAttrMatch.Success)
        {
            try
            {
                attrs = AttributeParser.Parse(trailingAttrMatch.Groups[1].Value);
            }
            catch
            {
                attrs = new AttributeList();
            }
            content = Regex.Replace(content, @"\s*\{.*\}\s*$", "");
        }
        else
        {
            if (!string.IsNullOrEmpty(rest))
            {
                var restLines = Regex.Split(rest, "\r\n|\r|\n", RegexOptions.None);
                if (restLines.Length > 0)
                {
                    var possibleAttrLine = restLines[0].Trim();
                    if (Regex.IsMatch(possibleAttrLine, @"^\{.*\}\s*$"))
                    {
                        try
                        {
                            attrs = AttributeParser.Parse(possibleAttrLine);
                        }
                        catch
                        {
                            attrs = new AttributeList();
                        }
                        rest = string.Join("\n", restLines.Skip(1));
                    }
                }
            }
        }

        var cleanContent = StripInlineMarkdown(content);

        string id = null!;
        if (!string.IsNullOrEmpty(attrs.Id))
        {
            // Use user-specified id but ensure uniqueness in converter.UsedHeaderIds
            // sanitize already handled by AttributeParser, but ensure uniqueness
            var candidate = attrs.Id!;
            if (_converter.AutoGenerateHeaderIds)
            {
                // respect uniqueness by using SlugGenerator.GenerateUnique
                candidate = SlugGenerator.GenerateUnique(candidate, _converter.UsedHeaderIds);
                _converter.UsedHeaderIds.Add(candidate);
            }
            else
            {
                // when auto-gen disabled, still avoid exact duplicates by a small safeguard:
                if (_converter.UsedHeaderIds.Contains(candidate))
                {
                    candidate = SlugGenerator.GenerateUnique(candidate, _converter.UsedHeaderIds);
                }
                _converter.UsedHeaderIds.Add(candidate);
            }

            id = candidate;
        }
        else if (_converter.AutoGenerateHeaderIds)
        {
            var baseSlug = SlugGenerator.Generate(cleanContent);
            id = SlugGenerator.GenerateUnique(baseSlug, _converter.UsedHeaderIds);
            _converter.UsedHeaderIds.Add(id);
        }
        else
        {
            id = GenerateId(cleanContent);
            // still track used id to avoid accidental duplicates later
            if (_converter.UsedHeaderIds.Contains(id))
            {
                id = SlugGenerator.GenerateUnique(id, _converter.UsedHeaderIds);
            }
            _converter.UsedHeaderIds.Add(id);
        }

        var attrParts = new List<string>();

        if (!string.IsNullOrEmpty(id))
            attrParts.Add($"id=\"{WebUtility.HtmlEncode(id)}\"");

        if (attrs.Classes != null && attrs.Classes.Any())
            attrParts.Add($"class=\"{WebUtility.HtmlEncode(string.Join(" ", attrs.Classes))}\"");

        if (attrs.Attributes != null && attrs.Attributes.Count > 0)
        {
            foreach (var kv in attrs.Attributes)
            {
                // AttributeParser sanitizes names; encode names and values for safety
                var name = WebUtility.HtmlEncode(kv.Key);
                if (kv.Value == null)
                {
                    // boolean attribute
                    attrParts.Add(name);
                }
                else
                {
                    attrParts.Add($"{name}=\"{WebUtility.HtmlEncode(kv.Value)}\"");
                }
            }
        }

        var htmlAttrs = attrParts.Count > 0 ? " " + string.Join(" ", attrParts) : string.Empty;

        // Anchor link: keep original behavior of emitting anchor only when AutoGenerateHeaderIds is enabled.
        string anchorLink = string.Empty;
        if (_converter.AutoGenerateHeaderIds && !string.IsNullOrEmpty(id))
        {
            anchorLink = $" <a href=\"#{WebUtility.HtmlEncode(id)}\" class=\"header-anchor\" aria-label=\"Anchor\">#</a>";
        }

        // Get heading number if numbering is enabled
        var headingNumber = _converter.GetHeadingNumber(level);
        var numberPrefix = headingNumber != null ? $"<span class=\"heading-number\">{WebUtility.HtmlEncode(headingNumber)}</span>" : string.Empty;

        // Copy button: add when EnableAnchorLinkCopy is enabled and anchor link exists (requires AutoGenerateHeaderIds)
        string copyButton = string.Empty;
        if (_converter.EnableAnchorLinkCopy && _converter.AutoGenerateHeaderIds && !string.IsNullOrEmpty(id))
        {
            copyButton = $" <button class=\"copy-anchor-link\" type=\"button\" aria-label=\"Copy link to clipboard\" data-anchor-id=\"{WebUtility.HtmlEncode(id)}\">Copy link</button>";
        }

        _converter.Headers.Add(new Header { Level = level, Text = cleanContent, Id = id });

        var processedContent = _converter.ApplyInlineRulesToContent(content);

        var headerHtml = $"<h{level}{htmlAttrs}>{numberPrefix}{processedContent}{anchorLink}{copyButton}</h{level}>";

        if (!string.IsNullOrEmpty(rest))
        {
            return headerHtml + "\n" + rest;
        }

        return headerHtml;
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
        // Remove trailing attribute list if the caller somehow didn't strip it
        text = Regex.Replace(text, @"\s*\{.*\}\s*$", "");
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
