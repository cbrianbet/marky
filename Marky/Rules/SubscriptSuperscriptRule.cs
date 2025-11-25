using System.Text.RegularExpressions;

namespace Marky
{
    public class SubscriptSuperscriptRule : IParseRule
    {
        public string Apply(string markdown)
        {
            if (string.IsNullOrEmpty(markdown))
                return markdown;

            var result = markdown;
            
            // First pass: Handle superscript but avoid footnote syntax [^1]
            result = ProcessSuperscript(result);
            
            // Second pass: Handle subscript  
            result = ProcessSubscript(result);
            
            return result;
        }

        private string ProcessSuperscript(string text)
        {
            // Match superscript but exclude footnote references [^1]
            return Regex.Replace(text, @"(?<!\[)\^([^\^\s]+([^\^]*[^\^\s]+)?)\^(?!\])", match =>
            {
                var content = match.Groups[1].Value;
                return IsValidFormatting(content) ? $"<sup>{content}</sup>" : match.Value;
            });
        }

        private string ProcessSubscript(string text)
        {
            // Match subscript patterns: ~content~
            return Regex.Replace(text, @"~([^~\s]+([^~]*[^~\s]+)?)~", match =>
            {
                var content = match.Groups[1].Value;
                return IsValidFormatting(content) ? $"<sub>{content}</sub>" : match.Value;
            });
        }

        private bool IsValidFormatting(string content)
        {
            return !string.IsNullOrWhiteSpace(content) &&
                   content.Trim().Length > 0 &&
                   !content.All(c => c == '^' || c == '~');
        }

        public static bool ContainsSubscriptSuperscript(string markdown)
        {
            return !string.IsNullOrEmpty(markdown) &&
                   (markdown.Contains('^') || markdown.Contains('~'));
        }
    }
}