using System.Text.RegularExpressions;
using System.Text;

namespace Marky.Rules;

public class FootnoteReferenceRule : IParseRule
{
    private static readonly Regex HtmlTagRegex = new Regex("<[^>]+>", RegexOptions.Compiled);
    private static readonly Regex FootnoteRefRegex = new Regex(@"\[\^(\d+)\]", RegexOptions.Compiled);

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
        return FootnoteRefRegex.Replace(plainText, match =>
        {
            var id = match.Groups[1].Value;
            return $"<sup id=\"fnref:{id}\"><a href=\"#fn:{id}\" class=\"footnote-ref\">{id}</a></sup>";
        });
    }
}
