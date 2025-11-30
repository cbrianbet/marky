using Xunit;

namespace Marky.Tests.RuleTests;

public class TocTest
{
    private readonly MarkdownConverter _converter = new();

    [Fact]
    public void Convert_WithTocOptionAndPlaceholder_GeneratesTocForMultipleHeaderLevels()
    {
        // Arrange
        var markdown = @"
[TOC]

# Header 1
## Header 2
### Header 3
";

        // Act
        var html = _converter.Convert(markdown, true);

        // Assert
        Assert.Contains("<ul>", html);
        Assert.Contains("<li><a href=\"#header-1\">Header 1</a></li>", html);
        Assert.Contains("<li><a href=\"#header-2\">Header 2</a></li>", html);
        Assert.Contains("<li><a href=\"#header-3\">Header 3</a></li>", html);
        Assert.Contains("</ul>", html);
        Assert.DoesNotContain("[TOC]", html);
    }

    [Fact]
    public void Convert_WithTocOptionButNoPlaceholder_DoesNotInsertToc()
    {
        // Arrange
        var markdown = @"
# Header 1
Some text here.
## Header 2
";

        // Act
        var html = _converter.Convert(markdown, true);

        // Assert
        Assert.DoesNotContain("<ul>", html);
        Assert.DoesNotContain("<li>", html);
        Assert.Contains("<h1 id=\"header-1\">Header 1</h1>", html);
    }

    [Fact]
    public void Convert_WithoutTocOptionButWithPlaceholder_RendersPlaceholderAsText()
    {
        // Arrange
        var markdown = @"
[TOC]

# Header 1
";

        // Act
        var html = _converter.Convert(markdown, false);

        // Assert
        Assert.Contains("<p>[TOC]</p>", html);
        Assert.DoesNotContain("<ul>", html);
    }

    [Fact]
    public void Convert_WithHeadersContainingSpecialCharacters_GeneratesUrlFriendlyIds()
    {
        // Arrange
        var markdown = @"
[TOC]

# Header with spaces & special Chars!
## Another one? Yes.
";

        // Act
        var html = _converter.Convert(markdown, true);

        // Assert
        Assert.Contains("<h1 id=\"header-with-spaces--special-chars\">Header with spaces & special Chars!</h1>", html);
        Assert.Contains("<h2 id=\"another-one-yes\">Another one? Yes.</h2>", html);
        Assert.Contains("<li><a href=\"#header-with-spaces--special-chars\">Header with spaces & special Chars!</a></li>", html);
        Assert.Contains("<li><a href=\"#another-one-yes\">Another one? Yes.</a></li>", html);
    }

    [Fact]
    public void Convert_WithNoHeaders_GeneratesEmptyToc()
    {
        // Arrange
        var markdown = @"
[TOC]

Some paragraph text without any headers.
";

        // Act
        var html = _converter.Convert(markdown, true);

        // Assert
        Assert.Contains("<ul>\n</ul>", html);
        Assert.DoesNotContain("<li>", html);
    }

    [Fact]
    public void Convert_WithDuplicateHeaders_GeneratesTocWithDuplicateEntries()
    {
        // Arrange
        var markdown = @"
[TOC]

# Header
## Sub Header
# Header
";

        // Act
        var html = _converter.Convert(markdown, true);

        // Assert
        var expectedToc = "<ul>\n" +
                          "<li><a href=\"#header\">Header</a></li>\n" +
                          "<li><a href=\"#sub-header\">Sub Header</a></li>\n" +
                          "<li><a href=\"#header-1\">Header</a></li>\n" +
                          "</ul>";
        Assert.Contains(expectedToc, html);
    }

    [Fact]
    public void Convert_WithHeadersContainingInlineMarkdown_StripsMarkdownInToc()
    {
        // Arrange
        var markdown = @"
[TOC]

# Header with **bold** text
## And *italic*
";
        
        // Act
        var html = _converter.Convert(markdown, true);

        // Assert
        Assert.Contains("<h1 id=\"header-with-bold-text\">Header with <strong>bold</strong> text</h1>", html);
        Assert.Contains("<h2 id=\"and-italic\">And <em>italic</em></h2>", html);
        Assert.Contains("<li><a href=\"#header-with-bold-text\">Header with bold text</a></li>", html);
        Assert.Contains("<li><a href=\"#and-italic\">And italic</a></li>", html);
    }
}
