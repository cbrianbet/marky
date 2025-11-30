using System.Text.RegularExpressions;

namespace Marky.Rules;

/// <summary>
/// Parses progress bar syntax: [progress n%] or [progress n% "label"]
/// Generates HTML5 progress elements with optional labels.
/// </summary>
public class ProgressBarRule : IParseRule
{
    // Matches [progress 75%] or [progress 75% "Loading..."]
    // Also matches negative numbers to allow clamping
    private static readonly Regex ProgressPattern = new(
        @"\[progress\s+(-?\d+(?:\.\d+)?)\s*%(?:\s+""([^""]*)"")?\]",
        RegexOptions.Compiled | RegexOptions.IgnoreCase
    );

    private readonly string _cssClass;
    private readonly bool _showPercentage;

    /// <summary>
    /// Initializes a new instance of the ProgressBarRule.
    /// </summary>
    /// <param name="cssClass">Optional CSS class to add to the progress wrapper.</param>
    /// <param name="showPercentage">Whether to show the percentage value as text.</param>
    public ProgressBarRule(string cssClass = "", bool showPercentage = true)
    {
        _cssClass = cssClass;
        _showPercentage = showPercentage;
    }

    public string Apply(string markdown)
    {
        if (string.IsNullOrEmpty(markdown) || !ContainsProgressBar(markdown))
        {
            return markdown;
        }

        return ProgressPattern.Replace(markdown, match =>
        {
            var percentageStr = match.Groups[1].Value;
            var label = match.Groups[2].Success ? match.Groups[2].Value : null;

            // Parse and validate percentage
            if (!decimal.TryParse(percentageStr, out var percentage))
            {
                return match.Value; // Return original if parsing fails
            }

            // Clamp percentage to 0-100 range
            if (percentage < 0)
            {
                percentage = 0;
            }
            else if (percentage > 100)
            {
                percentage = 100;
            }

            return GenerateProgressBarHtml(percentage, label);
        });
    }

    /// <summary>
    /// Generates the HTML for a progress bar.
    /// </summary>
    private string GenerateProgressBarHtml(decimal percentage, string? label)
    {
        var percentageValue = (int)Math.Round(percentage);
        var escapedLabel = !string.IsNullOrEmpty(label) 
            ? System.Net.WebUtility.HtmlEncode(label) 
            : null;

        var cssClassAttr = !string.IsNullOrEmpty(_cssClass) 
            ? $" class=\"{_cssClass}\"" 
            : "";

        var labelHtml = !string.IsNullOrEmpty(escapedLabel)
            ? $"<span class=\"progress-label\">{escapedLabel}</span> "
            : "";

        var percentageText = _showPercentage 
            ? $"<span class=\"progress-percentage\">{percentageValue}%</span>"
            : "";

        // HTML5 progress element with proper attributes
        var progressElement = $"<progress value=\"{percentageValue}\" max=\"100\" " +
                            $"aria-valuenow=\"{percentageValue}\" " +
                            $"aria-valuemin=\"0\" " +
                            $"aria-valuemax=\"100\"" +
                            (!string.IsNullOrEmpty(escapedLabel) ? $" aria-label=\"{escapedLabel}\"" : "") +
                            $">{percentageValue}%</progress>";

        return $"<div{cssClassAttr} class=\"progress-bar-wrapper\">" +
               $"{labelHtml}{progressElement}{percentageText}" +
               "</div>";
    }

    /// <summary>
    /// Checks if the markdown contains progress bar syntax.
    /// </summary>
    public static bool ContainsProgressBar(string markdown)
    {
        return !string.IsNullOrEmpty(markdown) && 
               markdown.Contains("[progress", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Validates if a string is a valid progress bar syntax.
    /// </summary>
    public static bool IsValidProgressBar(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var match = ProgressPattern.Match(text);
        if (!match.Success)
        {
            return false;
        }

        // Check if percentage is a valid number
        if (decimal.TryParse(match.Groups[1].Value, out var percentage))
        {
            return percentage >= 0 && percentage <= 100;
        }

        return false;
    }

    /// <summary>
    /// Counts the number of progress bars in the markdown.
    /// </summary>
    public static int CountProgressBars(string markdown)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return 0;
        }

        return ProgressPattern.Matches(markdown).Count;
    }

    /// <summary>
    /// Extracts all progress bar values from the markdown.
    /// </summary>
    public static ProgressBarInfo[] ExtractProgressBars(string markdown)
    {
        if (string.IsNullOrEmpty(markdown))
        {
            return Array.Empty<ProgressBarInfo>();
        }

        var matches = ProgressPattern.Matches(markdown);
        var results = new ProgressBarInfo[matches.Count];

        for (int i = 0; i < matches.Count; i++)
        {
            var match = matches[i];
            decimal.TryParse(match.Groups[1].Value, out var percentage);
            var label = match.Groups[2].Success ? match.Groups[2].Value : null;

            results[i] = new ProgressBarInfo
            {
                Percentage = percentage,
                Label = label
            };
        }

        return results;
    }
}

/// <summary>
/// Represents information about a progress bar.
/// </summary>
public class ProgressBarInfo
{
    public decimal Percentage { get; set; }
    public string? Label { get; set; }
}

