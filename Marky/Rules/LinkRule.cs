using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Marky.Utils;

namespace Marky.Rules
{
    /// <summary>
    /// A rule to convert Markdown links ([text](url "title"){...}) into HTML anchor tags with custom attributes.
    /// </summary>
    public class LinkRule : IParseRule
    {
        // [text](url "optional title"){optional attrs}
        private static readonly Regex LinkRegex = new(
            @"\[(?<text>[^\]]*)\]" +
            @"\(" +
            @"\s*(?<url>[^)\s]*)" + 
                @"(?:\s+(?:" +
                    @"""(?<title_dq>[^""]*)""|" +   
                    @"'(?<title_sq>[^']*)'|" +      
                    @"(?<title_unq>[^)]+)" +    
                @"))?" +
            @"\s*\)" +
            @"(?:\s*\{(?<attrs>[^}]*)\})?",    
            RegexOptions.Compiled);

        private bool _rewriteMdLinks;
        private bool _openExternalLinksInNewTab = false; // default false for backward compatibility

        public void Configure(bool rewriteMdLinks, bool openExternalLinksInNewTab = true)
        {
            _rewriteMdLinks = rewriteMdLinks;
            _openExternalLinksInNewTab = openExternalLinksInNewTab;
        }

        /// <summary>
        /// Determines if a URL is external (starts with http://, https://, or //)
        /// </summary>
        private static bool IsExternalLink(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return false;

            var trimmedUrl = url.Trim();
            return trimmedUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                   trimmedUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                   trimmedUrl.StartsWith("//", StringComparison.OrdinalIgnoreCase);
        }

        public string Apply(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return markdown;

            return LinkRegex.Replace(markdown, match =>
            {
                var text = match.Groups["text"].Value;
                var url  = match.Groups["url"].Value;

                // --- Title extraction ---
                string title = string.Empty;
                if (match.Groups["title_dq"].Success)
                    title = match.Groups["title_dq"].Value;
                else if (match.Groups["title_sq"].Success)
                    title = match.Groups["title_sq"].Value;
                else if (match.Groups["title_unq"].Success)
                    title = match.Groups["title_unq"].Value.Trim();

                // --- .md → .html rewriting for internal links ---
                if (_rewriteMdLinks &&
                    url.EndsWith(".md", StringComparison.OrdinalIgnoreCase) &&
                    !url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    url = Path.ChangeExtension(url, ".html");
                }

                // --- Attribute list from {...} ---
                var attrsRaw = match.Groups["attrs"].Success ? match.Groups["attrs"].Value : string.Empty;
                var attrList = AttributeParser.Parse(attrsRaw);

                // Inject title unless user explicitly set one in attrs
                if (!string.IsNullOrEmpty(title) && !attrList.Attributes.ContainsKey("title"))
                {
                    attrList.Attributes["title"] = title;
                }

                // Turn AttributeList into HTML attributes
                var parsedAttributes = attrList.ToHtmlAttributes();

                // --- External link handling (target/rel) ---
                bool isExternal = _openExternalLinksInNewTab && IsExternalLink(url);

                var attributeParts = new List<string>();

                if (!string.IsNullOrEmpty(parsedAttributes))
                {
                    // parsedAttributes looks like: id="..." class="..." data-x="..."
                    // It's already a space-separated list of attribute fragments
                    attributeParts.Add(parsedAttributes.Trim());
                }

                if (isExternal)
                {
                    // If target or rel already in parsed attributes, don't duplicate
                    var lower = parsedAttributes?.ToLowerInvariant() ?? string.Empty;

                    if (!lower.Contains("target="))
                    {
                        attributeParts.Add("target=\"_blank\"");
                    }

                    if (!lower.Contains("rel="))
                    {
                        attributeParts.Add("rel=\"noopener noreferrer\"");
                    }
                }

                var allAttributes = attributeParts.Count > 0
                    ? " " + string.Join(" ", attributeParts)
                    : string.Empty;

                return $"<a href=\"{url}\"{allAttributes}>{text}</a>";
            });
        }
    }
}
