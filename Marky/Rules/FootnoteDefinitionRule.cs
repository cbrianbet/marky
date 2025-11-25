using System.Text.RegularExpressions;

namespace Marky.Rules;

public class FootnoteDefinitionRule : IParseRule
{
    private readonly MarkdownConverter _converter;

    public FootnoteDefinitionRule(MarkdownConverter converter)
    {
        _converter = converter;
    }

    public string Apply(string markdown)
    {
        var match = Regex.Match(markdown, @"^\[\^(\d+)\]:\s*(.*)");
        if (match.Success)
        {
            var id = match.Groups[1].Value;
            var content = match.Groups[2].Value.Trim();
            _converter.Footnotes[id] = content;
            return string.Empty; // Footnote definitions are not rendered directly in the body
        }
        return markdown;
    }
}