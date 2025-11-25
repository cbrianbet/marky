using System.Text.RegularExpressions;
using EmojiToolkit;

namespace Marky.Rules
{
    /// <summary>
    /// A rule to convert Markdown emoji shortcodes (e.g., :smile:) into Unicode emoji characters.
    /// </summary>
    public class EmojiRule : IParseRule
    {
        private static readonly Regex EmojiRegex = new(":([a-zA-Z0-9_+-]+):", RegexOptions.Compiled);

        public string Apply(string markdown)
        {
            return EmojiRegex.Replace(markdown, match =>
            {
                var shortcode = match.Value;
                var unicode = Emoji.Raw(shortcode);
                return string.IsNullOrEmpty(unicode) ? match.Value : unicode;
            });
        }
    }
}
