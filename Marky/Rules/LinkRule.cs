using System.Text.RegularExpressions;
using Marky.Utils;

namespace Marky.Rules;

/// <summary>
/// A rule to convert Markdown links ([text](url){...}) into HTML anchor tags with custom attributes.
/// </summary>
public class LinkRule : IParseRule
{
    private static readonly Regex LinkRegex = new(@"(?:\[(.*?)\]\((.*?)\))(?:\{(.*?)\})?", RegexOptions.Compiled);
    private bool _rewriteMdLinks;

    public void Configure(bool rewriteMdLinks)
    {
        _rewriteMdLinks = rewriteMdLinks;
    }

    /// <inheritdoc/>
    public string Apply(string markdown)
    {
        return LinkRegex.Replace(markdown, match =>
        {
            string text = match.Groups[1].Value;
            string url = match.Groups[2].Value;
            string attributes = match.Groups.Count > 3 ? match.Groups[3].Value : string.Empty;

            if (_rewriteMdLinks && url.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("http"))
            {
                url = Path.ChangeExtension(url, ".html");
            }

            string parsedAttributes = AttributeParser.Parse(attributes);

            return $"<a href=\"{url}\"{(string.IsNullOrEmpty(parsedAttributes) ? "" : " ")}{parsedAttributes}>{text}</a>";
        });
    }
}