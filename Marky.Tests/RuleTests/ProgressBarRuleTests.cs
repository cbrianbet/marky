using Xunit;
using Marky.Rules;

namespace Marky.Tests.RuleTests;

public class ProgressBarRuleTests
{
    private readonly MarkdownConverter _converter = new();

    [Fact]
    public void Convert_ShouldHandleBasicProgressBar()
    {
        var markdown = "[progress 75%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<progress", result);
        Assert.Contains("value=\"75\"", result);
        Assert.Contains("max=\"100\"", result);
        Assert.Contains("aria-valuenow=\"75\"", result);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarWithLabel()
    {
        var markdown = "[progress 50% \"Loading...\"]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<progress", result);
        Assert.Contains("value=\"50\"", result);
        Assert.Contains("Loading...", result);
        Assert.Contains("aria-label=\"Loading...\"", result);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarInParagraph()
    {
        var markdown = "The task is [progress 80%] complete.";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<p>The task is", result);
        Assert.Contains("<progress", result);
        Assert.Contains("value=\"80\"", result);
        Assert.Contains(" complete.</p>", result);
    }

    [Fact]
    public void Convert_ShouldHandleMultipleProgressBars()
    {
        var markdown = "Task 1: [progress 25%] Task 2: [progress 75%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("value=\"25\"", result);
        Assert.Contains("value=\"75\"", result);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(result, "<progress").Count);
    }

    [Fact]
    public void Convert_ShouldHandleZeroPercent()
    {
        var markdown = "[progress 0%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("value=\"0\"", result);
        Assert.Contains("<progress", result);
    }

    [Fact]
    public void Convert_ShouldHandleHundredPercent()
    {
        var markdown = "[progress 100%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("value=\"100\"", result);
        Assert.Contains("<progress", result);
    }

    [Fact]
    public void Convert_ShouldHandleDecimalPercentage()
    {
        var markdown = "[progress 33.5%]";
        var result = _converter.Convert(markdown);
        
        // Should round to nearest integer
        Assert.Contains("value=\"34\"", result);
        Assert.Contains("<progress", result);
    }

    [Fact]
    public void Convert_ShouldClampNegativePercentage()
    {
        var markdown = "[progress -10%]";
        var result = _converter.Convert(markdown);
        
        // Should clamp to 0
        Assert.Contains("value=\"0\"", result);
    }

    [Fact]
    public void Convert_ShouldClampOverHundredPercentage()
    {
        var markdown = "[progress 150%]";
        var result = _converter.Convert(markdown);
        
        // Should clamp to 100
        Assert.Contains("value=\"100\"", result);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarWithEmptyLabel()
    {
        var markdown = "[progress 60% \"\"]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<progress", result);
        Assert.Contains("value=\"60\"", result);
        // Empty label should not appear
        Assert.DoesNotContain("aria-label=\"\"", result);
    }

    [Fact]
    public void Convert_ShouldHtmlEncodeLabel()
    {
        var markdown = "[progress 50% \"<script>alert('xss')</script>\"]";
        var result = _converter.Convert(markdown);
        
        Assert.DoesNotContain("<script>", result);
        Assert.Contains("&lt;script&gt;", result);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarInList()
    {
        var markdown = "* Task 1 [progress 30%]\n* Task 2 [progress 70%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<ul>", result);
        Assert.Contains("value=\"30\"", result);
        Assert.Contains("value=\"70\"", result);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarInHeader()
    {
        var markdown = "# Progress: [progress 90%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<h1", result);
        Assert.Contains("<progress", result);
        Assert.Contains("value=\"90\"", result);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarInBlockquote()
    {
        var markdown = "> Status: [progress 45%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<blockquote>", result);
        Assert.Contains("<progress", result);
        Assert.Contains("value=\"45\"", result);
    }

    [Fact]
    public void Convert_ShouldIncludeAccessibilityAttributes()
    {
        var markdown = "[progress 65%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("aria-valuenow=\"65\"", result);
        Assert.Contains("aria-valuemin=\"0\"", result);
        Assert.Contains("aria-valuemax=\"100\"", result);
    }

    [Fact]
    public void Convert_ShouldIncludeProgressWrapper()
    {
        var markdown = "[progress 55%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("progress-bar-wrapper", result);
    }

    [Fact]
    public void Convert_ShouldShowPercentageText()
    {
        var markdown = "[progress 85%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("progress-percentage", result);
        Assert.Contains(">85%</span>", result);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarWithLabelAndShowBoth()
    {
        var markdown = "[progress 40% \"Uploading\"]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("progress-label", result);
        Assert.Contains("Uploading", result);
        Assert.Contains("progress-percentage", result);
        Assert.Contains(">40%</span>", result);
    }

    [Fact]
    public void Convert_ShouldHandleCaseInsensitiveProgressKeyword()
    {
        var markdown = "[PROGRESS 70%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<progress", result);
        Assert.Contains("value=\"70\"", result);
    }

    [Fact]
    public void Convert_ShouldHandleMixedCaseProgressKeyword()
    {
        var markdown = "[Progress 60%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<progress", result);
        Assert.Contains("value=\"60\"", result);
    }

    [Fact]
    public void Convert_ShouldIgnoreInvalidProgressSyntax()
    {
        var markdown = "[progress]";
        var result = _converter.Convert(markdown);
        
        // Should not convert invalid syntax
        Assert.DoesNotContain("<progress", result);
    }

    [Fact]
    public void Convert_ShouldIgnoreProgressWithoutPercentSign()
    {
        var markdown = "[progress 50]";
        var result = _converter.Convert(markdown);
        
        // Should not convert without % sign
        Assert.DoesNotContain("<progress", result);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarWithSpecialCharactersInLabel()
    {
        var markdown = "[progress 55% \"Loading & Processing...\"]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<progress", result);
        Assert.Contains("&amp;", result); // HTML encoded ampersand
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarWithQuotesInLabel()
    {
        var markdown = "[progress 75% \"File 'example.txt' uploaded\"]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<progress", result);
        Assert.Contains("example.txt", result);
    }

    [Fact]
    public void ContainsProgressBar_ShouldReturnTrueForValidSyntax()
    {
        var markdown = "Text with [progress 50%] bar";
        Assert.True(ProgressBarRule.ContainsProgressBar(markdown));
    }

    [Fact]
    public void ContainsProgressBar_ShouldReturnFalseForNoProgressBar()
    {
        var markdown = "Text without progress bar";
        Assert.False(ProgressBarRule.ContainsProgressBar(markdown));
    }

    [Fact]
    public void IsValidProgressBar_ShouldReturnTrueForValidSyntax()
    {
        Assert.True(ProgressBarRule.IsValidProgressBar("[progress 50%]"));
        Assert.True(ProgressBarRule.IsValidProgressBar("[progress 0%]"));
        Assert.True(ProgressBarRule.IsValidProgressBar("[progress 100%]"));
        Assert.True(ProgressBarRule.IsValidProgressBar("[progress 75% \"Loading\"]"));
    }

    [Fact]
    public void IsValidProgressBar_ShouldReturnFalseForInvalidSyntax()
    {
        Assert.False(ProgressBarRule.IsValidProgressBar("[progress]"));
        Assert.False(ProgressBarRule.IsValidProgressBar("[progress 50]"));
        Assert.False(ProgressBarRule.IsValidProgressBar("progress 50%"));
        Assert.False(ProgressBarRule.IsValidProgressBar(""));
        Assert.False(ProgressBarRule.IsValidProgressBar(null!));
    }

    [Fact]
    public void CountProgressBars_ShouldReturnCorrectCount()
    {
        var markdown = "[progress 25%] and [progress 75%]";
        Assert.Equal(2, ProgressBarRule.CountProgressBars(markdown));
    }

    [Fact]
    public void CountProgressBars_ShouldReturnZeroForNoProgressBars()
    {
        var markdown = "No progress bars here";
        Assert.Equal(0, ProgressBarRule.CountProgressBars(markdown));
    }

    [Fact]
    public void ExtractProgressBars_ShouldReturnCorrectInfo()
    {
        var markdown = "[progress 30%] and [progress 70% \"Loading\"]";
        var extracted = ProgressBarRule.ExtractProgressBars(markdown);
        
        Assert.Equal(2, extracted.Length);
        Assert.Equal(30, extracted[0].Percentage);
        Assert.Null(extracted[0].Label);
        Assert.Equal(70, extracted[1].Percentage);
        Assert.Equal("Loading", extracted[1].Label);
    }

    [Fact]
    public void ExtractProgressBars_ShouldReturnEmptyForNoProgressBars()
    {
        var markdown = "No progress bars";
        var extracted = ProgressBarRule.ExtractProgressBars(markdown);
        
        Assert.Empty(extracted);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarWithSpacesInPercentage()
    {
        var markdown = "[progress  65  %]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<progress", result);
        Assert.Contains("value=\"65\"", result);
    }

    [Fact]
    public void Convert_ShouldHandleMultipleProgressBarsInDifferentParagraphs()
    {
        var markdown = "First task: [progress 25%]\n\nSecond task: [progress 80%]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("value=\"25\"", result);
        Assert.Contains("value=\"80\"", result);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(result, "<p>").Count);
    }

    [Fact]
    public void Convert_ShouldHandleProgressBarWithLongLabel()
    {
        var markdown = "[progress 50% \"This is a very long label for the progress bar that describes the operation in detail\"]";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<progress", result);
        Assert.Contains("This is a very long label", result);
        Assert.Contains("value=\"50\"", result);
    }
}

