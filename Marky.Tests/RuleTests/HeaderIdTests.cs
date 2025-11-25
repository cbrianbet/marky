using Marky;
using Xunit;

namespace Marky.Tests.RuleTests;

/// <summary>
/// Tests for auto-generated header IDs with anchor links feature.
/// </summary>
public class HeaderIdTests
{
    [Fact]
    public void Convert_WithAutoIdsEnabled_GeneratesSlugIdsAndAnchorLinks()
    {
        // Arrange
        var converter = new MarkdownConverter { AutoGenerateHeaderIds = true };
        var markdown = "# Hello World\n## Test Header";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        Assert.Contains("<h1 id=\"hello-world\">Hello World <a href=\"#hello-world\" class=\"header-anchor\" aria-label=\"Anchor\">#</a></h1>", result);
        Assert.Contains("<h2 id=\"test-header\">Test Header <a href=\"#test-header\" class=\"header-anchor\" aria-label=\"Anchor\">#</a></h2>", result);
        Assert.Equal(2, converter.Headers.Count);
        Assert.Equal("hello-world", converter.Headers[0].Id);
        Assert.Equal("test-header", converter.Headers[1].Id);
    }

    [Fact]
    public void Convert_WithDuplicateHeaders_AddsNumericSuffixes()
    {
        // Arrange
        var converter = new MarkdownConverter { AutoGenerateHeaderIds = true };
        var markdown = @"# Header
## Sub Header
# Header
# Header
## Sub Header";

        // Act
        var result = converter.Convert(markdown);

        // Assert - Verify all IDs are unique
        var ids = converter.Headers.Select(h => h.Id).ToList();
        Assert.True(ids.Count == ids.Distinct().Count(), "All header IDs should be unique");
        
        // Verify correct IDs in Headers list (order matters)
        // First duplicate gets -1, second gets -2, etc.
        Assert.Equal("header", converter.Headers[0].Id);
        Assert.Equal("sub-header", converter.Headers[1].Id);
        Assert.Equal("header-1", converter.Headers[2].Id);
        Assert.Equal("header-2", converter.Headers[3].Id);
        Assert.Equal("sub-header-1", converter.Headers[4].Id);
        
        // Verify the HTML contains all the expected IDs (order doesn't matter for Contains)
        Assert.Contains("id=\"header\"", result);
        Assert.Contains("id=\"header-1\"", result);
        Assert.Contains("id=\"header-2\"", result);
        Assert.Contains("id=\"sub-header\"", result);
        Assert.Contains("id=\"sub-header-1\"", result);
        
        // Verify anchor links are present
        Assert.Contains("href=\"#header\"", result);
        Assert.Contains("href=\"#header-1\"", result);
        Assert.Contains("href=\"#header-2\"", result);
        Assert.Contains("href=\"#sub-header\"", result);
        Assert.Contains("href=\"#sub-header-1\"", result);
    }

    [Fact]
    public void Convert_WithUnicodeAndSpecialCharacters_HandlesCorrectly()
    {
        // Arrange
        var converter = new MarkdownConverter { AutoGenerateHeaderIds = true };
        var markdown = @"# Café & Restaurant
## 中文标题
### Hello! @#$% World
#### Test_Underscore/Slash";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // Unicode é should be transliterated to e, & becomes hyphen, multiple hyphens collapsed
        Assert.Contains("<h1 id=\"cafe-restaurant\">Café & Restaurant <a href=\"#cafe-restaurant\" class=\"header-anchor\" aria-label=\"Anchor\">#</a></h1>", result);
        
        // Chinese characters should be handled (may become empty or default, depending on implementation)
        // Since Chinese chars don't transliterate, they'll be removed, resulting in empty slug -> "header"
        Assert.Contains("<h2 id=\"header\">中文标题 <a href=\"#header\" class=\"header-anchor\" aria-label=\"Anchor\">#</a></h2>", result);
        
        // Special characters should be removed or converted to hyphens
        Assert.Contains("<h3 id=\"hello-world\">Hello! @#$% World <a href=\"#hello-world\" class=\"header-anchor\" aria-label=\"Anchor\">#</a></h3>", result);
        
        // Underscores and slashes should become hyphens
        Assert.Contains("<h4 id=\"test-underscore-slash\">Test_Underscore/Slash <a href=\"#test-underscore-slash\" class=\"header-anchor\" aria-label=\"Anchor\">#</a></h4>", result);
    }

    [Fact]
    public void Convert_WithEdgeCases_HandlesCorrectly()
    {
        // Arrange
        var converter = new MarkdownConverter { AutoGenerateHeaderIds = true };
        var markdown = @"# Only Special !@#$%^&*()
##   
### Very Long Header That Should Be Truncated If It Exceeds The Maximum Length Limit And Should Still Work Correctly Even With Many Words And Characters
#### 
##### Multiple    Spaces   Here
###### Leading and trailing - hyphens -";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // Verify all IDs are unique
        var ids = converter.Headers.Select(h => h.Id).ToList();
        Assert.True(ids.Count == ids.Distinct().Count(), "All header IDs should be unique");
        
        // "Only Special" has valid words, so it becomes "only-special" (not "header")
        Assert.Contains("id=\"only-special\"", result);
        var onlySpecialHeader = converter.Headers.FirstOrDefault(h => h.Text.Contains("Only Special"));
        Assert.NotNull(onlySpecialHeader);
        Assert.Equal("only-special", onlySpecialHeader.Id);
        
        // Empty/whitespace headers -> should default to "header" or variants
        var emptyHeaders = converter.Headers.Where(h => string.IsNullOrWhiteSpace(h.Text.Trim())).ToList();
        foreach (var emptyHeader in emptyHeaders)
        {
            Assert.True(emptyHeader.Id.StartsWith("header"), $"Empty header should start with 'header', but got '{emptyHeader.Id}'");
            Assert.Contains($"id=\"{emptyHeader.Id}\"", result);
        }
        
        // Very long header -> should be truncated to 255 chars max
        var longHeader = converter.Headers.FirstOrDefault(h => h.Text.Contains("Very Long Header"));
        Assert.NotNull(longHeader);
        Assert.True(longHeader.Id.Length <= 255, $"Long header ID should be <= 255 chars, but was {longHeader.Id.Length}");
        Assert.Contains($"id=\"{longHeader.Id}\"", result);
        
        // Multiple spaces -> should collapse to single hyphens
        Assert.Contains("id=\"multiple-spaces-here\"", result);
        var multipleSpacesHeader = converter.Headers.FirstOrDefault(h => h.Text.Contains("Multiple") && h.Text.Contains("Spaces"));
        Assert.NotNull(multipleSpacesHeader);
        Assert.Equal("multiple-spaces-here", multipleSpacesHeader.Id);
        
        // Leading/trailing hyphens -> should be trimmed
        Assert.Contains("id=\"leading-and-trailing-hyphens\"", result);
        var hyphensHeader = converter.Headers.FirstOrDefault(h => h.Text.Contains("Leading and trailing"));
        Assert.NotNull(hyphensHeader);
        Assert.Equal("leading-and-trailing-hyphens", hyphensHeader.Id);
    }

    [Fact]
    public void Convert_WithAutoIdsDisabled_DoesNotGenerateIdsOrAnchorLinks()
    {
        // Arrange
        var converter = new MarkdownConverter { AutoGenerateHeaderIds = false };
        var markdown = "# Hello World\n## Test Header";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // Should use legacy GenerateId method (basic implementation)
        Assert.Contains("<h1 id=\"hello-world\">Hello World</h1>", result);
        Assert.Contains("<h2 id=\"test-header\">Test Header</h2>", result);
        
        // Should NOT contain anchor links
        Assert.DoesNotContain("header-anchor", result);
        Assert.DoesNotContain("aria-label=\"Anchor\"", result);
    }

    [Fact]
    public void Convert_WithSetextHeaders_GeneratesIdsAndAnchorLinks()
    {
        // Arrange
        var converter = new MarkdownConverter { AutoGenerateHeaderIds = true };
        var markdown = @"Setext H1
==========
Setext H2
----------";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        Assert.Contains("<h1 id=\"setext-h1\">Setext H1 <a href=\"#setext-h1\" class=\"header-anchor\" aria-label=\"Anchor\">#</a></h1>", result);
        Assert.Contains("<h2 id=\"setext-h2\">Setext H2 <a href=\"#setext-h2\" class=\"header-anchor\" aria-label=\"Anchor\">#</a></h2>", result);
        Assert.Equal(2, converter.Headers.Count);
    }

    [Fact]
    public void Convert_WithMixedHeaderTypesAndDuplicates_HandlesCorrectly()
    {
        // Arrange
        var converter = new MarkdownConverter { AutoGenerateHeaderIds = true };
        var markdown = @"# Header
Setext Header
=============
# Header
## Sub
Setext Header
=============";

        // Act
        var result = converter.Convert(markdown);

        // Assert - Verify all IDs are unique
        var ids = converter.Headers.Select(h => h.Id).ToList();
        Assert.True(ids.Count == ids.Distinct().Count(), "All header IDs should be unique");
        
        // Verify correct IDs in Headers list
        Assert.Equal("header", converter.Headers[0].Id);
        Assert.Equal("setext-header", converter.Headers[1].Id);
        Assert.Equal("header-1", converter.Headers[2].Id);
        Assert.Equal("sub", converter.Headers[3].Id);
        Assert.Equal("setext-header-1", converter.Headers[4].Id);
        
        // Verify the HTML contains all the expected IDs
        Assert.Contains("id=\"header\"", result);
        Assert.Contains("id=\"header-1\"", result);
        Assert.Contains("id=\"setext-header\"", result);
        Assert.Contains("id=\"setext-header-1\"", result);
        Assert.Contains("id=\"sub\"", result);
        
        // Verify anchor links are present
        Assert.Contains("href=\"#header\"", result);
        Assert.Contains("href=\"#header-1\"", result);
        Assert.Contains("href=\"#setext-header\"", result);
        Assert.Contains("href=\"#setext-header-1\"", result);
        Assert.Contains("href=\"#sub\"", result);
    }

    [Fact]
    public void Convert_WithHeadersContainingInlineMarkdown_StripsMarkdownForIdButKeepsInContent()
    {
        // Arrange
        var converter = new MarkdownConverter { AutoGenerateHeaderIds = true };
        var markdown = @"# Header with **bold** and *italic*
## `Code` and [Link](url)";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // ID should be based on stripped content
        Assert.Contains("id=\"header-with-bold-and-italic\"", result);
        Assert.Contains("id=\"code-and-link\"", result);
        
        // Verify anchor links
        Assert.Contains("href=\"#header-with-bold-and-italic\"", result);
        Assert.Contains("href=\"#code-and-link\"", result);
        
        // Verify content has formatting preserved
        Assert.Contains("<strong>bold</strong>", result);
        Assert.Contains("<em>italic</em>", result);
        Assert.Contains("<code>Code</code>", result);
        Assert.Contains("<a href=\"url\">Link</a>", result);
        
        // Headers list should have stripped text
        Assert.Equal("Header with bold and italic", converter.Headers[0].Text);
        Assert.Equal("Code and Link", converter.Headers[1].Text);
        
        // Verify IDs match
        Assert.Equal("header-with-bold-and-italic", converter.Headers[0].Id);
        Assert.Equal("code-and-link", converter.Headers[1].Id);
    }
}

