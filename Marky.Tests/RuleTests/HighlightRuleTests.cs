using Xunit;

namespace Marky.Tests.RuleTests;

public class HighlightRuleTests
{
    private readonly MarkdownConverter _converter = new();

    [Fact]
    public void Convert_ShouldHandleBasicHighlight()
    {
        var markdown = "This is ==highlighted text==.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark>highlighted text</mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleMultipleHighlights()
    {
        var markdown = "First ==highlight== and second ==highlight==.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark>highlight</mark>", result);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(result, "<mark>").Count);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightWithBold()
    {
        var markdown = "This is ==**bold highlighted**== text.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark><strong>bold highlighted</strong></mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightWithItalic()
    {
        var markdown = "This is ==*italic highlighted*== text.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark><em>italic highlighted</em></mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleBoldInsideHighlight()
    {
        var markdown = "Text with ==**bold** inside highlight==.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark><strong>bold</strong> inside highlight</mark>", result);
    }

    [Fact]
    public void Convert_ShouldNotMatchTripleEquals()
    {
        var markdown = "This ===should not=== match.";
        var result = _converter.Convert(markdown);
        Assert.DoesNotContain("<mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightInParagraph()
    {
        var markdown = "Normal text with ==highlight== in paragraph.";
        var expected = "<p>Normal text with <mark>highlight</mark> in paragraph.</p>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleHighlightInHeaders()
    {
        var markdown = "# Header with ==highlight==";
        var result = _converter.Convert(markdown);
        Assert.Contains("<h1", result);
        Assert.Contains("<mark>highlight</mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightInList()
    {
        var markdown = "* Item with ==highlighted== text";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark>highlighted</mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightInBlockquote()
    {
        var markdown = "> Quote with ==important== text";
        var result = _converter.Convert(markdown);
        Assert.Contains("<blockquote>", result);
        Assert.Contains("<mark>important</mark>", result);
    }

    [Fact]
    public void Convert_ShouldNotMatchAcrossNewlines()
    {
        var markdown = "Line one ==start\nend== line two";
        var result = _converter.Convert(markdown);
        // Should not create a mark tag across newlines
        Assert.DoesNotContain("<mark>start\nend</mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightWithCode()
    {
        var markdown = "Text with ==`code`== highlighted.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark><code>code</code></mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightWithLink()
    {
        var markdown = "Text with ==link text== to [link](http://example.com).";
        var result = _converter.Convert(markdown);
        // Highlight and links work separately
        Assert.Contains("<mark>link text</mark>", result);
        Assert.Contains("<a href=\"http://example.com\">link</a>", result);
    }

    [Fact]
    public void Convert_ShouldHandleNestedFormatting()
    {
        var markdown = "Text with ==**bold *italic* combined**== highlighted.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark>", result);
        Assert.Contains("<strong>", result);
        Assert.Contains("<em>", result);
    }

    [Fact]
    public void Convert_ShouldHandleMultipleParagraphsWithHighlight()
    {
        var markdown = "First ==paragraph== here.\n\nSecond ==paragraph== here.";
        var result = _converter.Convert(markdown);
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(result, "<mark>").Count);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightAtStartOfLine()
    {
        var markdown = "==Highlighted== at start.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark>Highlighted</mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightAtEndOfLine()
    {
        var markdown = "At end ==highlighted==";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark>highlighted</mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleConsecutiveHighlights()
    {
        var markdown = "==First== and ==Second==";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark>First</mark>", result);
        Assert.Contains("<mark>Second</mark>", result);
    }

    [Fact]
    public void Convert_ShouldHandleHighlightWithPunctuation()
    {
        var markdown = "Text ==highlighted, with punctuation!== here.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<mark>highlighted, with punctuation!</mark>", result);
    }

    [Fact]
    public void Convert_ShouldStripHighlightFromHeaderIds()
    {
        var markdown = "# Header with ==highlight==";
        var result = _converter.Convert(markdown);
        // The id should not contain the == markers
        Assert.Contains("id=\"header-with-highlight\"", result);
    }
}

