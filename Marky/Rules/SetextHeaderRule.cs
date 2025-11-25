using System.Text.RegularExpressions;

namespace Marky.Rules
{
    /// <summary>
    /// A rule to identify Setext-style headers (headers defined by a line of '=' or '-' characters).
    /// The actual processing is handled by the MarkdownConverter due to the need to look ahead.
    /// </summary>
    public class SetextHeaderRule : IParseRule
    {
        private static readonly Regex SetextH1Regex = new(@"^(=+)$");
        private static readonly Regex SetextH2Regex = new(@"^(-+)$");

        /// <summary>
        /// This rule doesn't apply to a single line in isolation. 
        /// The logic is handled within the MarkdownConverter.
        /// </summary>
        public string Apply(string markdown)
        {
            return markdown;
        }

        /// <summary>
        /// Checks if a line is a Setext H1 underline (e.g., "===").
        /// </summary>
        public static bool IsH1(string line) => SetextH1Regex.IsMatch(line.Trim());

        /// <summary>
        /// Checks if a line is a Setext H2 underline (e.g., "---").
        /// </summary>
        public static bool IsH2(string line) => SetextH2Regex.IsMatch(line.Trim());
    }
}
