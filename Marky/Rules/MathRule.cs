using System.Text.RegularExpressions;

namespace Marky.Rules;

/// <summary>
/// A rule to extract and protect LaTeX math content ($...$ and $$...$$).
/// </summary>
public class MathRule : IParseRule
{
    private readonly MarkdownConverter _converter;

    public MathRule(MarkdownConverter converter)
    {
        _converter = converter;
    }

    public string Apply(string markdown)
    {
        // 1. Block Math: $$ ... $$
        var processed = Regex.Replace(markdown, @"(?<!\\)\$\$(.+?)(?<!\\)\$\$", match =>
        {
            _converter.HasMath = true;
            var mathContent = System.Security.SecurityElement.Escape(match.Groups[1].Value);
            var html = $"<span class=\"math-display\">$$${{mathContent}}$$$</span>";
            return _converter.RegisterPlaceholder(html);
        }, RegexOptions.Singleline);

        // 2. Inline Math: $ ... $
        // Regex: (?<!\)\(.+?)(?<!\)\\(?<!\\)
        processed = Regex.Replace(processed, @"(?<!\\)\$(.+?)(?<!\\)\$", match =>
        {
            _converter.HasMath = true;
            var mathContent = System.Security.SecurityElement.Escape(match.Groups[1].Value);
            var html = $"<span class=\"math-inline\">${{mathContent}}$</span>";
            return _converter.RegisterPlaceholder(html);
        }, RegexOptions.Singleline);

        return processed;
    }
}
