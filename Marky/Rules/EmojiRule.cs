using System.Text;
using System.Text.RegularExpressions;
using Marky.Utils;
using EmojiToolkit;

namespace Marky.Rules
{
    /// <summary>
    /// Replaces emoji shortcodes (e.g. :tada:, :+1:) with Unicode emoji.
    /// - Prefer local EmojiDictionary (GitHub/Slack-style shortcodes)
    /// - Fallback to EmojiToolkit.Raw(...) for other shortcodes
    /// - Skip replacements inside inline code spans (`...`)
    /// - Respect escaped shortcodes: \:heart: -> :heart:
    /// </summary>
    public class EmojiRule : IParseRule
    {
        // Matches a shortcode like :tada: or :+1: (but not when preceded by backslash due to negative lookbehind)
        private static readonly Regex ShortcodeRegex = new Regex(
            @"(?<![A-Za-z0-9_\\])(:[+\-]?[A-Za-z0-9_+\-]+:)(?![A-Za-z0-9_])", 
            RegexOptions.Compiled);

        // Simple inline code span matcher (one-or-more backticks, non-greedy). We will skip matches.
        // This handles `code` and `` ``code with ` inside`` `` minimally.
        private static readonly Regex CodeSpanRegex = new Regex("(`+[^`]*?`+)", RegexOptions.Compiled | RegexOptions.Singleline);

        public string Apply(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return markdown;

            // We'll walk the string and skip code spans. For non-code segments, apply shortcode replacement.
            var sb = new StringBuilder();
            int lastIndex = 0;

            var matches = CodeSpanRegex.Matches(markdown);
            foreach (Match m in matches)
            {
                // Process text before the code span
                if (m.Index > lastIndex)
                {
                    var segment = markdown.Substring(lastIndex, m.Index - lastIndex);
                    sb.Append(ProcessShortcodesInSegment(segment));
                }

                // Append the code span as-is (do not alter)
                sb.Append(m.Value);
                lastIndex = m.Index + m.Length;
            }

            // Trailing segment after last code span
            if (lastIndex < markdown.Length)
            {
                var tail = markdown.Substring(lastIndex);
                sb.Append(ProcessShortcodesInSegment(tail));
            }

            // Unescape explicit \: escapes (we intentionally only unescape the '\:' sequence).
            // This ensures users can write '\:heart:' and get ':heart:' without conversion.
            var result = sb.ToString().Replace(@"\:", ":");

            return result;
        }

        private static string ProcessShortcodesInSegment(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            // Replace shortcodes found in the non-code segment
            string replaced = ShortcodeRegex.Replace(input, match =>
            {
                var token = match.Groups[1].Value; // e.g. ":tada:" or ":+1:"
                if (string.IsNullOrEmpty(token))
                    return match.Value;

                // 1. Try local EmojiDictionary first (GitHub/Slack-style support)
                if (EmojiDictionary.TryGetEmoji(token, out var emoji))
                {
                    return emoji ?? match.Value;
                }

                // 2. Fallback to EmojiToolkit.Raw (keeps existing behavior)
                try
                {
                    var raw = Emoji.Raw(token);
                    return string.IsNullOrEmpty(raw) ? match.Value : raw;
                }
                catch
                {
                    return match.Value;
                }
            });

            return replaced;
        }
    }
}
