using System.Text.RegularExpressions;
using System.Text;
using System.Linq;

namespace Marky.Rules;

public class AbbreviationRule : IParseRule
{
    private readonly MarkdownConverter _converter;
    private static readonly Regex HtmlTagRegex = new Regex("<[^>]+>", RegexOptions.Compiled);

    public AbbreviationRule(MarkdownConverter converter)
    {
        _converter = converter;
    }

    public string Apply(string markdown)
    {
        var resultBuilder = new StringBuilder();
        var lastIndex = 0;

        foreach (Match tagMatch in HtmlTagRegex.Matches(markdown))
        {
            // Process text before the HTML tag
            var plainText = markdown.Substring(lastIndex, tagMatch.Index - lastIndex);
            resultBuilder.Append(ProcessPlainText(plainText));

            // Append the HTML tag as is
            resultBuilder.Append(tagMatch.Value);
            lastIndex = tagMatch.Index + tagMatch.Length;
        }

        // Process any remaining plain text after the last HTML tag
        if (lastIndex < markdown.Length)
        {
            resultBuilder.Append(ProcessPlainText(markdown.Substring(lastIndex)));
        }

        return resultBuilder.ToString();
    }

    private string ProcessPlainText(string plainText)
    {
        // Sort abbreviations by length in descending order to ensure longer abbreviations are matched first
        foreach (var abbreviation in _converter.Abbreviations.OrderByDescending(a => a.Key.Length))
        {
            var pattern = $@"\b({Regex.Escape(abbreviation.Key)})\b";
            plainText = Regex.Replace(plainText, pattern, match =>
            {
                // Ensure we don't nest abbr tags or apply to already processed content
                if (match.Value.Contains("<abbr")) return match.Value;
                return $"<abbr title=\"{abbreviation.Value}\">{match.Groups[1].Value}</abbr>";
            });
        }
        return plainText;
    }
}
