using System.Text.RegularExpressions;

namespace Marky.Rules;

public class CitationDefinitionRule : IParseRule
{
    private readonly MarkdownConverter _converter;

    public CitationDefinitionRule(MarkdownConverter converter)
    {
        _converter = converter;
    }

    public string Apply(string markdown)
    {
        // Match citation definitions: [@key]: Citation text
        var match = Regex.Match(markdown, @"^\[@([a-zA-Z0-9_-]+)\]:\s*(.*)");
        if (match.Success)
        {
            var key = match.Groups[1].Value;
            var content = match.Groups[2].Value.Trim();
            _converter.Citations[key] = content;
            return string.Empty; // Citation definitions are not rendered directly in the body
        }
        return markdown;
    }
}

