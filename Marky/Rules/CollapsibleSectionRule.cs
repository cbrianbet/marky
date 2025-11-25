using System.Text.RegularExpressions;

namespace Marky.Rules;

public class CollapsibleSectionRule : IParseRule
{
    private static readonly Regex CollapsibleStartPattern = new(
        @"^\+\+\+\s*(.*)$",  // Changed to capture group 1 with .* instead of .+
        RegexOptions.Compiled
    );

    public string Apply(string markdown)
    {
        return markdown;
    }

    public static bool IsCollapsibleStart(string line)
    {
        return CollapsibleStartPattern.IsMatch(line);
    }

    public static string ExtractTitle(string line)
    {
        var match = CollapsibleStartPattern.Match(line);
        var title = match.Groups[1].Value.Trim();
        return string.IsNullOrEmpty(title) ? "Details" : title;
    }
}