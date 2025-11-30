using System.Text.RegularExpressions;

namespace Marky.Rules
{
    public class TabbedCodeBlockRule : IParseRule
    {
        // Matches opening fence: ```tabs (3 backticks)
        private static readonly Regex TabbedCodeBlockRegex =
            new(@"^(\s*)```tabs\s*$", RegexOptions.Compiled);

        public string Apply(string markdown)
        {
            // Not actually used in the state machine; return input unchanged
            return markdown;
        }

        public static bool IsTabbedCodeBlock(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return false;

            var firstLine = markdown.Replace("\r\n", "\n")
                .Split('\n')
                .FirstOrDefault() ?? string.Empty;
            return TabbedCodeBlockRegex.IsMatch(firstLine);
        }
    }
}

