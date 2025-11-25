using System.Text.RegularExpressions;
using System.Text;

namespace Marky.Rules;

public class CitationRule : IParseRule
{
    private readonly MarkdownConverter _converter;
    private static readonly Regex HtmlTagRegex = new Regex("<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex CitationRefRegex = new Regex(@"\[@([a-zA-Z0-9_-]+)\]", RegexOptions.Compiled);

    public CitationRule(MarkdownConverter converter)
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
        return CitationRefRegex.Replace(plainText, match =>
        {
            var key = match.Groups[1].Value;
            
            // Track that this citation was used
            if (_converter.Citations.ContainsKey(key))
            {
                _converter.UsedCitations.Add(key);
            }
            
            return $"<sup><a href=\"#cite:{key}\" class=\"citation-ref\">[{key}]</a></sup>";
        });
    }
}

