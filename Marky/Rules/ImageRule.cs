using System.IO;
using System.Text.RegularExpressions;
using Marky.Utils;

namespace Marky.Rules;

/// <summary>
/// A rule to convert Markdown images (![alt](src){...}) into HTML img tags with custom attributes.
/// </summary>
public class ImageRule : IParseRule
{
    private static readonly Regex ImageRegex = new(@"!\[(.*?)\]\((.*?)\)(?:\{(.*?)\})?", RegexOptions.Compiled);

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
            string alt = match.Groups[1].Value;
            string src = match.Groups[2].Value;
            string attributes = match.Groups.Count > 3 ? match.Groups[3].Value : string.Empty;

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

            string parsedAttributes = AttributeParser.Parse(attributes);

            return $"<img src=\"{src}\" alt=\"{alt}\"{(string.IsNullOrEmpty(parsedAttributes) ? "" : " ")}{parsedAttributes}>";
        });
    }

    private static bool IsLocalPath(string path)
    {
        return !path.StartsWith("http://") && !path.StartsWith("https://") && !path.StartsWith("www.");
    }
}
