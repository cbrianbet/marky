using System.Text.RegularExpressions;

namespace Marky.Rules
{
    public class FencedCodeBlockRule : IParseRule
    {
        // Just used to detect opening fences
        private static readonly Regex FencedCodeBlockRegex =
            new(@"^(\s*)```(?<info>.*)$", RegexOptions.Compiled);


        public string Apply(string markdown)
        {
            // Not actually used in the state machine; return input unchanged
            return markdown;
        }

        public static bool IsFencedCodeBlock(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return false;

            var firstLine = markdown.Replace("\r\n", "\n")
                .Split('\n')
                .FirstOrDefault() ?? string.Empty;
            return FencedCodeBlockRegex.IsMatch(firstLine);
        }

        public static string GetLanguage(string markdown)
        {
            var firstLine = markdown.Replace("\r\n", "\n")
                .Split('\n')
                .FirstOrDefault() ?? string.Empty;
            var match = FencedCodeBlockRegex.Match(firstLine);
            if (!match.Success) return string.Empty;

            var info = match.Groups["info"].Value ?? string.Empty;
            var token = info.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault() ?? string.Empty;
            return Regex.Replace(token.ToLowerInvariant(), @"[^a-z0-9_\-]", string.Empty);
        }

        public static ISet<int>? GetHighlightLines(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return null;

            var firstLine = markdown.Replace("\r\n", "\n").Split('\n').FirstOrDefault() ?? string.Empty;
            var match = FencedCodeBlockRegex.Match(firstLine);
            if (!match.Success || match.Groups.Count <= 2)
                return null;

            var info = match.Groups[2].Value;

            // Look for {...}
            var braceMatch = Regex.Match(info, @"\{([^}]*)\}");
            if (!braceMatch.Success)
                return null;

            var inner = braceMatch.Groups[1].Value;
            if (string.IsNullOrWhiteSpace(inner))
                return null;

            var result = new HashSet<int>();

            foreach (var part in inner.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                // ranges: 2-4
                if (part.Contains('-'))
                {
                    var bits = part.Split('-', 2, StringSplitOptions.RemoveEmptyEntries);
                    if (bits.Length == 2 &&
                        int.TryParse(bits[0], out var start) &&
                        int.TryParse(bits[1], out var end) &&
                        start > 0 &&
                        end >= start)
                    {
                        for (var i = start; i <= end; i++)
                            result.Add(i);
                    }
                }
                else if (int.TryParse(part, out var lineNo) && lineNo > 0)
                {
                    result.Add(lineNo);
                }
            }

            return result.Count == 0 ? null : result;
        }

    }
}