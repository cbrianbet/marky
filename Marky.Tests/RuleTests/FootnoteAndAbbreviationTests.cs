using Marky.Rules;
using Xunit;
using System.Collections.Generic;

namespace Marky.Tests.RuleTests;

public class FootnoteAndAbbreviationTests
{
    [Fact]
    public void FootnoteReferenceRule_ShouldConvertReferenceToHtml()
    {
        var rule = new FootnoteReferenceRule();
        var markdown = "Text with a footnote[^2].";
        var expected = "Text with a footnote<sup id=\"fnref:2\"><a href=\"#fn:2\" class=\"footnote-ref\">2</a></sup>.";
        Assert.Equal(expected, rule.Apply(markdown));
    }

    [Fact]
    public void MarkdownConverter_ShouldConvertAbbreviation()
    {
        var markdown = "This is HTML.\n\n*[HTML]: Hyper Text Markup Language";
        var converter = new MarkdownConverter();
        var result = converter.Convert(markdown);
        var expected = "<p>This is <abbr title=\"Hyper Text Markup Language\">HTML</abbr>.</p>";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void MarkdownConverter_ShouldHandleMultipleAbbreviations()
    {
        var markdown = "HTML and CSS are great.\n\n*[HTML]: Hyper Text Markup Language\n*[CSS]: Cascading Style Sheets";
        var converter = new MarkdownConverter();
        var result = converter.Convert(markdown);
        var expected = "<p><abbr title=\"Hyper Text Markup Language\">HTML</abbr> and <abbr title=\"Cascading Style Sheets\">CSS</abbr> are great.</p>";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void MarkdownConverter_ShouldPrioritizeLongerAbbreviations()
    {
        var markdown = "This is CSS3.\n\n*[CSS]: Cascading Style Sheets\n*[CSS3]: Cascading Style Sheets Level 3";
        var converter = new MarkdownConverter();
        var result = converter.Convert(markdown);
        var expected = "<p>This is <abbr title=\"Cascading Style Sheets Level 3\">CSS3</abbr>.</p>";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void MarkdownConverter_ShouldHandleFootnotesAndAbbreviationsIntegration()
    {
        var markdown = "This is some text with a footnote[^1] and an abbreviation HTML.\n\n" +
                       "*[HTML]: Hyper Text Markup Language\n" +
                       "[^1]: This is the content of the first footnote.";
        var converter = new MarkdownConverter();
        var result = converter.Convert(markdown);

        Assert.Contains("<p>This is some text with a footnote", result);
        Assert.Contains("<sup id=\"fnref:1\"><a href=\"#fn:1\" class=\"footnote-ref\">1</a></sup>", result);
        Assert.Contains(" and an abbreviation <abbr title=\"Hyper Text Markup Language\">HTML</abbr>.</p>", result);
        Assert.Contains("<section class=\"footnotes\">", result);
        Assert.Contains("  <ol>", result);
        Assert.Contains("    <li id=\"fn:1\">", result);
        Assert.Contains("      <p>This is the content of the first footnote. <a href=\"#fnref:1\" class=\"footnote-backref\">&#8617;</a></p>", result);
        Assert.Contains("  </ol>", result);
        Assert.Contains("</section>", result);
    }
}
