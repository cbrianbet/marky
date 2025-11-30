using System;
using System.Net;
using System.Text.RegularExpressions;

namespace Marky.Rules
{
    /// <summary>
    /// Inline rule that converts plain-text URLs into HTML anchor tags.
    /// Supports http/https/ftp and optionally www.-prefixed URLs.
    /// Skips code spans and tries to avoid touching existing HTML/link contexts.
    /// </summary>
    public class AutoLinkRule : IParseRule
    {
        /// <summary>
        /// Enables or disables auto-linking altogether.
        /// </summary>
        public bool AutoLinkEnabled { get; set; } = true;

        /// <summary>
        /// If true, adds target="_blank" to generated links.
        /// </summary>
        public bool AutoLinkOpenInNewTab { get; set; } = false;

        /// <summary>
        /// If true, adds rel="noopener noreferrer" to generated links.
        /// </summary>
        public bool AutoLinkAddRelNoopener { get; set; } = true;

        // Matches code spans using backticks: `code` or ``code``
        private static readonly Regex CodeSpanRegex = new(
            @"(``.*?``|`.*?`)",
            RegexOptions.Compiled | RegexOptions.Singleline);

        // URL pattern:
        //  - http://, https://, ftp://...
        //  - or www.example.com
        private static readonly Regex UrlRegex = new(
            @"(?<![""'=])(?<!\]\()(?:\b(?<proto>(?:https?|ftp)://[^\s<>()]+)|\b(?<www>www\.[^\s<>()]+))",
            RegexOptions.Compiled | RegexOptions.IgnoreCase);
        
        // Matches complete <a ...>...</a> blocks
        private static readonly Regex AnchorRegex = new(
            @"(<a\b[^>]*>.*?<\/a>)",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);
        
        public string Apply(string markdown)
        {
            if (!AutoLinkEnabled || string.IsNullOrEmpty(markdown))
                return markdown;

            // First, protect existing <a ...>...</a> blocks.
            var anchorSplit = AnchorRegex.Split(markdown);
            for (int i = 0; i < anchorSplit.Length; i++)
            {
                var segment = anchorSplit[i];
                if (segment.Length == 0)
                    continue;

                // If this segment is an <a>...</a>, leave it unchanged
                if (segment.StartsWith("<a", StringComparison.OrdinalIgnoreCase))
                    continue;

                // For non-anchor segments, we still need to respect code spans
                var parts = CodeSpanRegex.Split(segment);
                for (int j = 0; j < parts.Length; j++)
                {
                    var part = parts[j];
                    if (part.Length == 0)
                        continue;

                    // If this part is a code span (starts and ends with backtick), skip it
                    if (part.StartsWith("`") && part.EndsWith("`"))
                        continue;

                    // Otherwise, auto-link URLs in this part
                    parts[j] = UrlRegex.Replace(part, UrlMatchEvaluator);
                }

                anchorSplit[i] = string.Join(string.Empty, parts);
            }

            return string.Join(string.Empty, anchorSplit);
        }

        private string UrlMatchEvaluator(Match match)
        {
            string urlText;
            string href;

            if (match.Groups["proto"].Success)
            {
                urlText = match.Groups["proto"].Value;
                href = urlText;
            }
            else
            {
                urlText = match.Groups["www"].Value;
                href = "http://" + urlText; // normalize www. to http://
            }

            // Strip trailing sentence punctuation (.,!?:;) from URL text/href
            var trailing = string.Empty;
            while (urlText.Length > 0 &&
                   ".,!?:;".IndexOf(urlText[^1]) >= 0)
            {
                trailing = urlText[^1] + trailing;
                urlText = urlText[..^1];
                href = href[..^1];
            }

            if (string.IsNullOrEmpty(urlText))
            {
                // Nothing left; just return original match
                return match.Value;
            }

            var encodedHref = WebUtility.HtmlEncode(href);
            var encodedText = WebUtility.HtmlEncode(urlText);

            var attrs = $" href=\"{encodedHref}\"";

            if (AutoLinkOpenInNewTab)
                attrs += " target=\"_blank\"";

            if (AutoLinkAddRelNoopener)
                attrs += " rel=\"noopener noreferrer\"";

            var anchor = $"<a{attrs}>{encodedText}</a>";

            return anchor + trailing;
        }
    }
}
