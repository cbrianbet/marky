using Marky;
using Xunit;

namespace Marky.Tests.RuleTests;

public class LinkAttributeListTests
{
    private readonly MarkdownConverter _converter = new();

    [Fact]
    public void Link_WithAttributes_AppliesIdAndClass()
    {
        // Arrange
        var markdown = "[Click me](https://example.com){#link-id .btn .primary data-x=1}";

        // Act
        var html = _converter.Convert(markdown);

        // Assert
        Assert.Contains("<a ", html);
        Assert.Contains("href=\"https://example.com\"", html);
        Assert.Contains(">Click me</a>", html);

        Assert.Contains("id=\"link-id\"", html);
        Assert.Contains("class=\"btn primary\"", html); // or merged equivalent
        Assert.Contains("data-x=\"1\"", html);

        // Attribute list should not leak into output
        Assert.DoesNotContain("{#link-id .btn .primary data-x=1}", html);
    }

    [Fact]
    public void Link_WithTitleAndAttributes_PreservesTitle()
    {
        // Arrange
        var markdown = "[Alt](https://example.com \"Title here\"){.thumb}";

        // Act
        var html = _converter.Convert(markdown);

        // Assert
        Assert.Contains("<a ", html);
        Assert.Contains("href=\"https://example.com\"", html);
        Assert.Contains(">Alt</a>", html);

        Assert.Contains("title=\"Title here\"", html);
        Assert.Contains("class=\"thumb\"", html);
    }

    [Fact]
    public void Link_WithWhitespaceBeforeAttributes_StillParsesAttributes()
    {
        // Arrange
        var markdown = "[Click](https://example.com \"Title\") {.btn #link}";

        // Act
        var html = _converter.Convert(markdown);

        // Assert
        Assert.Contains("href=\"https://example.com\"", html);
        Assert.Contains(">Click</a>", html);

        Assert.Contains("title=\"Title\"", html);
        Assert.Contains("class=\"btn\"", html);
        Assert.Contains("id=\"link\"", html);

        // ensure we didn't render the raw attribute list
        Assert.DoesNotContain("{.btn #link}", html);
    }

    [Fact]
    public void Link_WithBooleanAttribute_RendersWithoutValue()
    {
        // Arrange
        var markdown = "[Click](https://example.com){.btn disabled}";

        // Act
        var html = _converter.Convert(markdown);

        // Assert
        Assert.Contains("href=\"https://example.com\"", html);
        Assert.Contains("class=\"btn\"", html);
        Assert.Contains("disabled", html);      // boolean attr present
        Assert.DoesNotContain("disabled=\"\"", html); // but not given an empty value
    }
}
