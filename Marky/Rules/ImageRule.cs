using System.IO;
using System.Text.RegularExpressions;
using Marky.Utils;

namespace Marky.Rules;

/// <summary>
/// A rule to convert Markdown images (![alt](src){...}) into HTML img tags with custom attributes.
/// </summary>
public class ImageRule : IParseRule
{
    private static readonly Regex ImageRegex = new(
        @"!\[(?<alt>[^\]]*)\]" +              // alt text
        @"\(" +
        @"\s*(?<src>[^)\s]+)" +           // src: up to first whitespace or ')'
        @"(?:\s+(?:" +
        @"""(?<title_dq>[^""]*)""|" + // "title"
        @"'(?<title_sq>[^']*)'|" +    // 'title'
        @"(?<title_unq>[^)]+)" +      // unquoted title up to ')'
        @"))?" +
        @"\s*\)" +
        @"(?:\{(?<attrs>[^}]*)\})?",          // optional { ... }
        RegexOptions.Compiled);

    private bool _copyAssets;
    private string? _inputDirectory;
    private string? _outputDirectory;

    public void Configure(bool copyAssets, string inputDirectory, string outputDirectory)
    {
        _copyAssets = copyAssets;
        _inputDirectory = inputDirectory;
        _outputDirectory = outputDirectory;
    }

    /// <inheritdoc/>
    public string Apply(string markdown)
    {
        return ImageRegex.Replace(markdown, match =>
        {
            var alt = match.Groups["alt"].Value;
            var src = match.Groups["src"].Value;

            // Pick whichever title group matched
            string title = string.Empty;
            if (match.Groups["title_dq"].Success)
                title = match.Groups["title_dq"].Value;
            else if (match.Groups["title_sq"].Success)
                title = match.Groups["title_sq"].Value;
            else if (match.Groups["title_unq"].Success)
                title = match.Groups["title_unq"].Value.Trim();

            var attrsText = match.Groups["attrs"].Success ? match.Groups["attrs"].Value : string.Empty;

            if (_copyAssets && !string.IsNullOrEmpty(_inputDirectory) && !string.IsNullOrEmpty(_outputDirectory) && IsLocalPath(src))
            {
                string sourcePath = Path.GetFullPath(Path.Combine(_inputDirectory, src));
                string destinationFileName = Path.GetFileName(sourcePath);
                string destinationPath = Path.Combine(_outputDirectory, "assets", destinationFileName);

                if (File.Exists(sourcePath))
                {
                    FileHandler.CopyFile(sourcePath, destinationPath);
                    src = $"assets/{destinationFileName}";
                }
            }

            // Parse attribute list 
            var attrList = AttributeParser.Parse(attrsText);

            // Inject title into attributes so it gets encoded and rendered
            if (!string.IsNullOrEmpty(title))
            {
                if (!attrList.Attributes.ContainsKey("title"))
                {
                    attrList.Attributes["title"] = title;
                }
            }

            string parsedAttributes = attrList.ToHtmlAttributes();

            return $"<img src=\"{src}\" alt=\"{alt}\"{(string.IsNullOrEmpty(parsedAttributes) ? "" : " " + parsedAttributes)}>";
        });
    }

    private static bool IsLocalPath(string path)
    {
        return !path.StartsWith("http://") && !path.StartsWith("https://") && !path.StartsWith("www.");
    }
}
