using System.Text.RegularExpressions;

namespace Marky.Rules;

/// <summary>
/// A rule to convert a Markdown blockquote line (> text) into its content.
/// The converter is responsible for wrapping the content in blockquote tags.
/// Supports nested blockquotes with multiple > markers.
/// </summary>
public class BlockquoteRule : IParseRule
{
    private static readonly Regex BlockquoteRegex = new(@"^>\s?(.*)");

    /// <inheritdoc/>
    public string Apply(string markdown)
    {
        var match = BlockquoteRegex.Match(markdown);
        if (match.Success)
        {
            // Return only the content; the converter will handle the tags.
            return match.Groups[1].Value;
        }
        return markdown;
    }

    /// <summary>
    /// Checks if a line is a blockquote item.
    /// </summary>
    public static bool IsBlockquote(string markdown) => BlockquoteRegex.IsMatch(markdown);

    /// <summary>
    /// Gets the nesting level of a blockquote by counting consecutive > markers.
    /// Returns 0 if not a blockquote.
    /// </summary>
    public static int GetNestingLevel(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return 0;

        int level = 0;
        int index = 0;
        
        while (index < markdown.Length)
        {
            // Skip leading whitespace
            while (index < markdown.Length && char.IsWhiteSpace(markdown[index]) && markdown[index] != '\n')
                index++;
            
            // Check for > marker
            if (index < markdown.Length && markdown[index] == '>')
            {
                level++;
                index++;
                
                // Skip optional space after >
                if (index < markdown.Length && markdown[index] == ' ')
                    index++;
            }
            else
            {
                break;
            }
        }
        
        return level;
    }

    /// <summary>
    /// Strips one level of blockquote markers from a line.
    /// If the line has "> > text", it returns "> text".
    /// </summary>
    public static string StripOneLevel(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown))
            return markdown;

        var match = BlockquoteRegex.Match(markdown);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }
        return markdown;
    }

    /// <summary>
    /// Strips N levels of blockquote markers from a line.
    /// </summary>
    public static string StripLevels(string markdown, int levels)
    {
        var result = markdown;
        for (int i = 0; i < levels && !string.IsNullOrWhiteSpace(result); i++)
        {
            if (IsBlockquote(result))
            {
                result = StripOneLevel(result);
            }
            else
            {
                break;
            }
        }
        return result;
    }
}