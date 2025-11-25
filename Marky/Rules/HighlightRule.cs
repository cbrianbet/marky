using System.Text.RegularExpressions;

namespace Marky.Rules;

public class HighlightRule : IParseRule
{
    private static readonly Regex HighlightPattern = new(
        @"(?<!=)==([^=\n]+?)==(?!=)",
        RegexOptions.Compiled
    );

    private static readonly Regex ColoredHighlightPattern = new(
        @"(?<!=)==\{([a-zA-Z]+)\}([^=\n]+?)==(?!=)",
        RegexOptions.Compiled
    );

    private readonly string _defaultClass;
    private readonly bool _enableColoredHighlights;
    private readonly Dictionary<string, string> _colorMap;

    public HighlightRule(string defaultClass = "", bool enableColoredHighlights = false)
    {
        _defaultClass = defaultClass;
        _enableColoredHighlights = enableColoredHighlights;
        _colorMap = InitializeColorMap();
    }

    public HighlightRule() : this("", false)
    {
    }

    private Dictionary<string, string> InitializeColorMap()
    {
        return new Dictionary<string, string>
        {
            { "yellow", "background-color: #ffeb3b;" },
            { "green", "background-color: #c3e6cb;" },
            { "blue", "background-color: #cce5ff;" },
            { "red", "background-color: #f5c6cb;" },
            { "orange", "background-color: #ffe5b4;" },
            { "pink", "background-color: #f8d7da;" },
            { "purple", "background-color: #e2d5f0;" }
        };
    }

    public string Apply(string markdown)
    {
        if (string.IsNullOrEmpty(markdown) || !ContainsHighlight(markdown))
        {
            return markdown;
        }

        var result = markdown;

        if (_enableColoredHighlights)
        {
            result = ApplyColoredHighlights(result);
        }

        result = ApplyStandardHighlights(result);

        return result;
    }

    private string ApplyColoredHighlights(string text)
    {
        return ColoredHighlightPattern.Replace(text, match =>
        {
            var color = match.Groups[1].Value.ToLower();
            var content = match.Groups[2].Value;

            if (string.IsNullOrWhiteSpace(content))
            {
                return match.Value;
            }

            if (_colorMap.TryGetValue(color, out var style))
            {
                return $"<mark style=\"{style}\">{content}</mark>";
            }

            return $"<mark>{content}</mark>";
        });
    }

    private string ApplyStandardHighlights(string text)
    {
        return HighlightPattern.Replace(text, match =>
        {
            var content = match.Groups[1].Value;

            if (string.IsNullOrWhiteSpace(content))
            {
                return match.Value;
            }

            if (!string.IsNullOrEmpty(_defaultClass))
            {
                return $"<mark class=\"{_defaultClass}\">{content}</mark>";
            }

            return $"<mark>{content}</mark>";
        });
    }

    public static bool ContainsHighlight(string markdown)
    {
        return !string.IsNullOrEmpty(markdown) && markdown.Contains("==");
    }

    public static bool IsValidHighlight(string text)
    {
        return !string.IsNullOrEmpty(text) && HighlightPattern.IsMatch(text);
    }

    public static int CountHighlights(string markdown)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return 0;
        }

        return HighlightPattern.Matches(markdown).Count;
    }

    public static string[] ExtractHighlightedText(string markdown)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return Array.Empty<string>();
        }

        var matches = HighlightPattern.Matches(markdown);
        var results = new string[matches.Count];

        for (int i = 0; i < matches.Count; i++)
        {
            results[i] = matches[i].Groups[1].Value;
        }

        return results;
    }

    public static string StripHighlightMarkers(string markdown)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return markdown;
        }

        return HighlightPattern.Replace(markdown, match => match.Groups[1].Value);
    }
}

