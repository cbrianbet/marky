using Xunit;

namespace Marky.Tests.RuleTests;

public class BlockquoteTests
{
    private readonly MarkdownConverter _converter = new();

    [Fact]
    public void Convert_ShouldHandleSingleLineBlockquote()
    {
        var markdown = "> Hello world";
        var expected = "<blockquote>\n<p>Hello world</p>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleMultiLineBlockquote()
    {
        var markdown = "> First line.\n> Second line.";
        var expected = "<blockquote>\n<p>First line.</p>\n<p>Second line.</p>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleBlockquoteWithInlineStyles()
    {
        var markdown = "> This is **bold** and *italic*.";
        var expected = "<blockquote>\n<p>This is <strong>bold</strong> and <em>italic</em>.</p>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldSeparateBlockquotesWithBlankLines()
    {
        var markdown = "> Quote one.\n\n> Quote two.";
        var expected = "<blockquote>\n<p>Quote one.</p>\n</blockquote>\n<blockquote>\n<p>Quote two.</p>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleParagraphThenBlockquote()
    {
        var markdown = "A normal paragraph.\n\n> A quote.";
        var expected = "<p>A normal paragraph.</p>\n<blockquote>\n<p>A quote.</p>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    // ===== NESTED BLOCKQUOTE TESTS =====

    [Fact]
    public void Convert_ShouldHandleSimpleNestedBlockquote()
    {
        var markdown = "> Level 1\n> > Level 2";
        var expected = "<blockquote>\n<p>Level 1</p>\n<blockquote>\n<p>Level 2</p>\n</blockquote>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleMultipleLinesInNestedBlockquote()
    {
        var markdown = "> Level 1\n> > Level 2 line 1\n> > Level 2 line 2\n> Back to level 1";
        var expected = "<blockquote>\n<p>Level 1</p>\n<blockquote>\n<p>Level 2 line 1</p>\n<p>Level 2 line 2</p>\n</blockquote>\n<p>Back to level 1</p>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleTripleNestedBlockquote()
    {
        var markdown = "> Level 1\n> > Level 2\n> > > Level 3\n> > Back to 2\n> Back to 1";
        var expected = "<blockquote>\n<p>Level 1</p>\n<blockquote>\n<p>Level 2</p>\n<blockquote>\n<p>Level 3</p>\n</blockquote>\n<p>Back to 2</p>\n</blockquote>\n<p>Back to 1</p>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleNestedBlockquoteWithBlankLines()
    {
        var markdown = "> Level 1\n>\n> > Level 2\n>\n> Back to level 1";
        var expected = "<blockquote>\n<p>Level 1</p>\n<blockquote>\n<p>Level 2</p>\n</blockquote>\n<p>Back to level 1</p>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleNestedBlockquoteWithInlineFormatting()
    {
        var markdown = "> **Bold** in level 1\n> > *Italic* in level 2\n> > `Code` in level 2";
        var expected = "<blockquote>\n<p><strong>Bold</strong> in level 1</p>\n<blockquote>\n<p><em>Italic</em> in level 2</p>\n<p><code>Code</code> in level 2</p>\n</blockquote>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleMultipleConsecutiveNestedBlockquotes()
    {
        var markdown = "> Level 1\n> > Nested A\n>\n> > Nested B\n> Back to 1";
        var expected = "<blockquote>\n<p>Level 1</p>\n<blockquote>\n<p>Nested A</p>\n</blockquote>\n<blockquote>\n<p>Nested B</p>\n</blockquote>\n<p>Back to 1</p>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleNestedBlockquoteWithLinks()
    {
        var markdown = "> Outer quote\n> > Nested with [link](http://example.com)";
        var expected = "<blockquote>\n<p>Outer quote</p>\n<blockquote>\n<p>Nested with <a href=\"http://example.com\">link</a></p>\n</blockquote>\n</blockquote>";
        Assert.Equal(expected, _converter.Convert(markdown));
    }

    [Fact]
    public void Convert_ShouldHandleDeepNesting()
    {
        var markdown = "> L1\n> > L2\n> > > L3\n> > > > L4";
        var result = _converter.Convert(markdown);
        
        // Verify it contains all nesting levels
        Assert.Contains("<blockquote>", result);
        Assert.Contains("L1", result);
        Assert.Contains("L2", result);
        Assert.Contains("L3", result);
        Assert.Contains("L4", result);
        
        // Count the number of blockquote opening tags (should be 4)
        var count = System.Text.RegularExpressions.Regex.Matches(result, "<blockquote>").Count;
        Assert.Equal(4, count);
    }

    [Fact]
    public void Convert_ShouldHandleNestedBlockquoteAfterParagraph()
    {
        var markdown = "Normal text.\n\n> Outer\n> > Inner";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<p>Normal text.</p>", result);
        Assert.Contains("<blockquote>", result);
        Assert.Contains("Outer", result);
        Assert.Contains("Inner", result);
    }

    [Fact]
    public void Convert_ShouldHandleNestedBlockquoteBeforeParagraph()
    {
        var markdown = "> Outer\n> > Inner\n\nNormal text.";
        var result = _converter.Convert(markdown);
        
        Assert.Contains("<blockquote>", result);
        Assert.Contains("Outer", result);
        Assert.Contains("Inner", result);
        Assert.Contains("<p>Normal text.</p>", result);
    }

    // ===== BLOCKQUOTE NESTING LEVEL TESTS =====

    [Fact]
    public void BlockquoteRule_GetNestingLevel_ShouldReturnZeroForNonBlockquote()
    {
        var line = "Regular text";
        var level = Marky.Rules.BlockquoteRule.GetNestingLevel(line);
        Assert.Equal(0, level);
    }

    [Fact]
    public void BlockquoteRule_GetNestingLevel_ShouldReturnOneForSingleLevel()
    {
        var line = "> Level 1";
        var level = Marky.Rules.BlockquoteRule.GetNestingLevel(line);
        Assert.Equal(1, level);
    }

    [Fact]
    public void BlockquoteRule_GetNestingLevel_ShouldReturnTwoForDoubleNested()
    {
        var line = "> > Level 2";
        var level = Marky.Rules.BlockquoteRule.GetNestingLevel(line);
        Assert.Equal(2, level);
    }

    [Fact]
    public void BlockquoteRule_GetNestingLevel_ShouldHandleNoSpaceAfterMarker()
    {
        var line = ">>Level 2";
        var level = Marky.Rules.BlockquoteRule.GetNestingLevel(line);
        Assert.Equal(2, level);
    }

    [Fact]
    public void BlockquoteRule_StripOneLevel_ShouldRemoveOneMarker()
    {
        var line = "> > Level 2";
        var result = Marky.Rules.BlockquoteRule.StripOneLevel(line);
        Assert.Equal("> Level 2", result);
    }

    [Fact]
    public void BlockquoteRule_StripLevels_ShouldRemoveMultipleMarkers()
    {
        var line = "> > > Level 3";
        var result = Marky.Rules.BlockquoteRule.StripLevels(line, 2);
        Assert.Equal("> Level 3", result);
    }
}
