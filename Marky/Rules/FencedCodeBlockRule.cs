using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Marky.Rules
{
    public class FencedCodeBlockRule : IParseRule
    {
        private static readonly Regex FencedCodeBlockRegex = new Regex(@"^(\s*)```(\S*)\s*$", RegexOptions.Compiled);

        public string Apply(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return markdown;

            // Normalize line endings and split into lines
            var normalized = markdown.Replace("\r\n", "\n");
            var lines = normalized.Split('\n');

            // Must have at least opening fence + one more line
            if (lines.Length < 2)
                return markdown;

            // Match opening fence
            var firstLine = lines[0];
            var m = FencedCodeBlockRegex.Match(firstLine);
            if (!m.Success)
                return markdown;

            var rawLang = m.Groups.Count > 2 ? m.Groups[2].Value : string.Empty;

            // Find closing fence: a line that is exactly ``` (possibly indented)
            int closingIndex = -1;
            for (int i = 1; i < lines.Length; i++)
            {
                var ln = lines[i];
                if (Regex.IsMatch(ln, @"^\s*```\s*$"))
                {
                    closingIndex = i;
                    break;
                }
            }

            if (closingIndex == -1)
                return markdown;

            // Extract code lines between the fences
            var codeLines = lines.Skip(1).Take(closingIndex - 1);
            var code = string.Join("\n", codeLines);

            // HTML-encode the code content
            var encoded = WebUtility.HtmlEncode(code);

            // Normalize and sanitize language token for class name
            string classAttr = string.Empty;
            if (!string.IsNullOrWhiteSpace(rawLang))
            {
                // Extract the first token (in case of extra attributes) and sanitize allowed chars
                var token = rawLang.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)[0];
                // allow letters, digits, hyphen and underscore in class names
                var sanitized = Regex.Replace(token.ToLowerInvariant(), @"[^a-z0-9_\-]", string.Empty);
                if (!string.IsNullOrEmpty(sanitized))
                    classAttr = $" class=\"language-{WebUtility.HtmlEncode(sanitized)}\"";
            }

            // Build the HTML block. Keep code inside <pre><code> and return it.
            var result = new StringBuilder();
            result.Append("<pre><code");
            result.Append(classAttr);
            result.Append(">");
            result.Append(encoded);
            result.Append("</code></pre>");

            // If there are trailing lines after the closing fence, append them unchanged (preserve rest)
            if (closingIndex + 1 < lines.Length)
            {
                var trailing = string.Join("\n", lines.Skip(closingIndex + 1));
                if (!string.IsNullOrEmpty(trailing))
                {
                    result.Append("\n");
                    result.Append(trailing);
                }
            }

            return result.ToString();
        }

        public static bool IsFencedCodeBlock(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return false;

            // Only true when the first line is a fence (this doesn't check closing fence)
            var firstLine = markdown.Replace("\r\n", "\n").Split('\n').FirstOrDefault() ?? string.Empty;
            return FencedCodeBlockRegex.IsMatch(firstLine);
        }

        public static string GetLanguage(string markdown)
        {
            var firstLine = markdown.Replace("\r\n", "\n").Split('\n').FirstOrDefault() ?? string.Empty;
            var match = FencedCodeBlockRegex.Match(firstLine);
            if (match.Success && match.Groups.Count > 2)
            {
                var token = match.Groups[2].Value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
                return Regex.Replace(token.ToLowerInvariant(), @"[^a-z0-9_\-]", string.Empty);
            }
            return string.Empty;
        }
    }
}
