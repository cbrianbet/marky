using System.Text.RegularExpressions;

namespace Marky.Rules;

public class AbbreviationDefinitionRule : IParseRule
{
    private readonly MarkdownConverter _converter;

    public AbbreviationDefinitionRule(MarkdownConverter converter)
    {
        _converter = converter;
    }

    public string Apply(string markdown)
    {
        var match = Regex.Match(markdown, @"^\*\[([^\]]+)\]:\s*(.*)");
        if (match.Success)
        {
            var abbreviation = match.Groups[1].Value;
            var fullForm = match.Groups[2].Value.Trim();
            _converter.Abbreviations[abbreviation] = fullForm;
            return string.Empty; // Abbreviation definitions are not rendered directly in the body
        }
        return markdown;
    }
}