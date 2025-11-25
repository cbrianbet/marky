using System.Text.RegularExpressions;

namespace Marky
{
    public class KeyboardRule : IParseRule
    {
        private static readonly Regex KeyboardRegex = new(
            @"\+\+(.*?)\+\+",  // More permissive pattern
            RegexOptions.Compiled
        );

        public string Apply(string? markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return markdown ?? string.Empty;

            return KeyboardRegex.Replace(markdown, match =>
            {
                var keyContent = match.Groups[1].Value.Trim();
                
                // Handle escaped plus signs
                keyContent = keyContent.Replace(@"\+", "+");
                
                return !string.IsNullOrEmpty(keyContent) 
                    ? $"<kbd>{EscapeHtml(keyContent)}</kbd>" 
                    : match.Value;
            });
        }

        private string EscapeHtml(string text)
        {
            return System.Net.WebUtility.HtmlEncode(text);
        }

        public static bool ContainsKeyboardShortcut(string? markdown)
        {
            return !string.IsNullOrEmpty(markdown) && 
                   KeyboardRegex.IsMatch(markdown);
        }
    }
}