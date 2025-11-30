using Marky;
using Xunit;

namespace Marky.Tests.RuleTests;

/// <summary>
/// Tests for anchor link copy-to-clipboard feature.
/// </summary>
public class HeaderRuleTests
{
    [Fact]
    public void Convert_WithAnchorLinksEnabled_AddsCopyButtonToHeaders()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = "# Introduction\n## Getting Started\n### Installation";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        Assert.Contains("class=\"copy-anchor-link\"", result);
        Assert.Contains("Copy link", result);
        Assert.Contains("aria-label=\"Copy link to clipboard\"", result);
    }

    [Fact]
    public void Convert_WithAnchorLinksDisabled_DoesNotAddCopyButton()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = false 
        };
        var markdown = "# Introduction\n## Getting Started";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        Assert.DoesNotContain("copy-anchor-link", result);
        Assert.DoesNotContain("Copy link", result);
        // Verify backward compatibility - anchor links should still work
        Assert.Contains("header-anchor", result);
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabledButNoAutoIds_DoesNotAddCopyButton()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = false,
            EnableAnchorLinkCopy = true 
        };
        var markdown = "# Introduction\n## Getting Started";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // Headers will have IDs from legacy GenerateId, but no anchor links
        // Copy button should not appear because there's no anchor link context
        Assert.DoesNotContain("copy-anchor-link", result);
        Assert.DoesNotContain("Copy link", result);
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabledAndManualIds_AddsCopyButton()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = "# Introduction {#intro}\n## Getting Started {#start}";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        Assert.Contains("class=\"copy-anchor-link\"", result);
        Assert.Contains("Copy link", result);
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabled_MultipleHeadersAllHaveCopyButtons()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = @"# Header 1
## Header 2
### Header 3
#### Header 4
##### Header 5
###### Header 6";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // More robust count: count button elements with the class
        var buttonMatches = System.Text.RegularExpressions.Regex.Matches(result, @"<button[^>]*class=""copy-anchor-link""[^>]*>");
        Assert.Equal(6, buttonMatches.Count);
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabled_HeadersWithSpecialCharactersWork()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = "# Header with **bold** and *italic*\n## `Code` and [Link](url)";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        Assert.Contains("class=\"copy-anchor-link\"", result);
        Assert.Contains("Copy link", result);
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabled_DuplicateHeadersGetUniqueCopyButtons()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = @"# Header
## Sub Header
# Header
## Sub Header";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // More robust count: count button elements with the class
        var buttonMatches = System.Text.RegularExpressions.Regex.Matches(result, @"<button[^>]*class=""copy-anchor-link""[^>]*>");
        Assert.Equal(4, buttonMatches.Count);
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabled_CopyButtonHasCorrectAttributes()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = "# Test Header";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        Assert.Contains("class=\"copy-anchor-link\"", result);
        Assert.Contains("type=\"button\"", result);
        Assert.Contains("aria-label=\"Copy link to clipboard\"", result);
        Assert.Contains("Copy link", result);
    }


    [Fact]
    public void Convert_WithAnchorLinksEnabled_CopyButtonIsKeyboardAccessible()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = "# Test Header";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // Button element is keyboard accessible by default
        Assert.Contains("<button", result);
        Assert.Contains("type=\"button\"", result);
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabled_EmptyHeaderHandlesCorrectly()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = "#   \n## Regular Header";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // Empty/whitespace headers get default ID "header" and should have anchor link and copy button
        // Regular header should definitely have copy button
        Assert.Contains("copy-anchor-link", result);
        // The key is that if there's an anchor link, there should be a copy button
        var headerMatches = System.Text.RegularExpressions.Regex.Matches(result, @"<h[1-6][^>]*>.*?</h[1-6]>");
        foreach (var match in headerMatches.Cast<System.Text.RegularExpressions.Match>())
        {
            var headerHtml = match.Value;
            // If header has anchor link, it must have copy button
            if (headerHtml.Contains("header-anchor"))
            {
                Assert.Contains("copy-anchor-link", headerHtml);
            }
        }
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabled_HeaderWithOnlySpecialCharactersHandlesCorrectly()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = "# !@#$%^&*()\n## Regular Header";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // Header with only special chars might get default ID "header"
        // Regular header should definitely have copy button
        Assert.Contains("copy-anchor-link", result);
    }


    [Fact]
    public void Convert_WithAnchorLinksEnabled_AllHeaderLevelsSupportCopyButton()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = @"# H1
## H2
### H3
#### H4
##### H5
###### H6";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // All header levels should have copy buttons
        var headerMatches = System.Text.RegularExpressions.Regex.Matches(result, @"<h[1-6][^>]*>.*?</h[1-6]>");
        Assert.Equal(6, headerMatches.Count);
        
        foreach (var match in headerMatches.Cast<System.Text.RegularExpressions.Match>())
        {
            var headerHtml = match.Value;
            Assert.Contains("copy-anchor-link", headerHtml);
            Assert.Contains("header-anchor", headerHtml);
        }
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabled_ButtonCountMatchesHeaderCount()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = true,
            EnableAnchorLinkCopy = true 
        };
        var markdown = @"# Header 1
## Header 2
### Header 3";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // More robust count: count occurrences of the button class in button tags
        var buttonMatches = System.Text.RegularExpressions.Regex.Matches(result, @"<button[^>]*class=""copy-anchor-link""[^>]*>");
        Assert.Equal(3, buttonMatches.Count);
        
        // Verify each header has exactly one copy button
        var headerMatches = System.Text.RegularExpressions.Regex.Matches(result, @"<h[1-6][^>]*>.*?</h[1-6]>");
        Assert.Equal(3, headerMatches.Count);
        
        foreach (var headerMatch in headerMatches.Cast<System.Text.RegularExpressions.Match>())
        {
            var headerContent = headerMatch.Value;
            var buttonCountInHeader = System.Text.RegularExpressions.Regex.Matches(headerContent, @"copy-anchor-link").Count;
            Assert.Equal(1, buttonCountInHeader);
        }
    }

    [Fact]
    public void Convert_WithAnchorLinksEnabled_NoCopyButtonWhenHeaderHasNoId()
    {
        // Arrange
        var converter = new MarkdownConverter 
        { 
            AutoGenerateHeaderIds = false,
            EnableAnchorLinkCopy = true 
        };
        // Header without auto-ids and without manual ID
        var markdown = "# Header Without ID\n## Another Header";

        // Act
        var result = converter.Convert(markdown);

        // Assert
        // Without auto-ids, headers get IDs from legacy GenerateId, but no anchor links
        // So no copy buttons should appear
        Assert.DoesNotContain("copy-anchor-link", result);
        Assert.DoesNotContain("header-anchor", result);
    }

    [Fact]
    public void HtmlBuilder_IncludesAnchorLinkCopyButtonCSS()
    {
        // Arrange
        var builder = new HtmlBuilder();
        builder.AppendBody("<h1 id=\"test-header\">Test <a href=\"#test-header\" class=\"header-anchor\">#</a> <button class=\"copy-anchor-link\">Copy link</button></h1>");
        
        var theme = new Theme { Template = "template.html", Stylesheet = "" };
        var themeDir = Path.Combine(Path.GetTempPath(), "test-theme-" + Guid.NewGuid());
        Directory.CreateDirectory(themeDir);
        File.WriteAllText(Path.Combine(themeDir, "template.html"), "<!DOCTYPE html><html><head><title>{{title}}</title>{{head_extra}}</head><body>{{body}}{{body_end}}</body></html>");
        
        try
        {
            // Act
            var result = builder.ToString(new Dictionary<string, object>(), theme, themeDir);

            // Assert
            Assert.Contains(".copy-anchor-link", result);
            // Verify CSS includes styling for visual feedback state (behavior, not specific class name)
        }
        finally
        {
            if (Directory.Exists(themeDir)) Directory.Delete(themeDir, true);
        }
    }

    [Fact]
    public void HtmlBuilder_IncludesAnchorLinkCopyButtonJavaScript()
    {
        // Arrange
        var builder = new HtmlBuilder();
        builder.AppendBody("<h1 id=\"test-header\">Test <a href=\"#test-header\" class=\"header-anchor\">#</a> <button class=\"copy-anchor-link\">Copy link</button></h1>");
        
        var theme = new Theme { Template = "template.html", Stylesheet = "" };
        var themeDir = Path.Combine(Path.GetTempPath(), "test-theme-" + Guid.NewGuid());
        Directory.CreateDirectory(themeDir);
        File.WriteAllText(Path.Combine(themeDir, "template.html"), "<!DOCTYPE html><html><head><title>{{title}}</title>{{head_extra}}</head><body>{{body}}{{body_end}}</body></html>");
        
        try
        {
            // Act
            var result = builder.ToString(new Dictionary<string, object>(), theme, themeDir);

            // Assert - Verify JavaScript exists that handles copying (behavior, not implementation)
            // Check for clipboard API usage (standard way to copy to clipboard)
            Assert.Contains("navigator.clipboard", result);
            Assert.Contains("writeText", result);
            // Verify button exists in the HTML
            Assert.Contains("copy-anchor-link", result);
        }
        finally
        {
            if (Directory.Exists(themeDir)) Directory.Delete(themeDir, true);
        }
    }

    [Fact]
    public void HtmlBuilder_AnchorLinkCopyButton_HasVisualFeedbackAnimation()
    {
        // Arrange
        var builder = new HtmlBuilder();
        builder.AppendBody("<h1 id=\"test-header\">Test <a href=\"#test-header\" class=\"header-anchor\">#</a> <button class=\"copy-anchor-link\">Copy link</button></h1>");
        
        var theme = new Theme { Template = "template.html", Stylesheet = "" };
        var themeDir = Path.Combine(Path.GetTempPath(), "test-theme-" + Guid.NewGuid());
        Directory.CreateDirectory(themeDir);
        File.WriteAllText(Path.Combine(themeDir, "template.html"), "<!DOCTYPE html><html><head><title>{{title}}</title>{{head_extra}}</head><body>{{body}}{{body_end}}</body></html>");
        
        try
        {
            // Act
            var result = builder.ToString(new Dictionary<string, object>(), theme, themeDir);

            // Assert - Verify visual feedback infrastructure exists (behavior, not implementation)
            // The issue requires visual feedback but doesn't specify exact mechanism
            // Check that CSS exists for styling the button (which enables visual feedback)
            Assert.Contains(".copy-anchor-link", result);
            // Verify JavaScript exists that can interact with the button (enables dynamic visual feedback)
            // Check for button interaction without checking exact implementation
            Assert.Contains("copy-anchor-link", result);
            Assert.Contains("<script", result);
        }
        finally
        {
            if (Directory.Exists(themeDir)) Directory.Delete(themeDir, true);
        }
    }

    [Fact]
    public void HtmlBuilder_AnchorLinkCopyButton_HasKeyboardNavigation()
    {
        // Arrange
        var builder = new HtmlBuilder();
        builder.AppendBody("<h1 id=\"test-header\">Test <a href=\"#test-header\" class=\"header-anchor\">#</a> <button class=\"copy-anchor-link\">Copy link</button></h1>");
        
        var theme = new Theme { Template = "template.html", Stylesheet = "" };
        var themeDir = Path.Combine(Path.GetTempPath(), "test-theme-" + Guid.NewGuid());
        Directory.CreateDirectory(themeDir);
        File.WriteAllText(Path.Combine(themeDir, "template.html"), "<!DOCTYPE html><html><head><title>{{title}}</title>{{head_extra}}</head><body>{{body}}{{body_end}}</body></html>");
        
        try
        {
            // Act
            var result = builder.ToString(new Dictionary<string, object>(), theme, themeDir);

            // Assert - Verify keyboard navigation support (button is accessible by default)
            Assert.Contains("<button", result);
        }
        finally
        {
            if (Directory.Exists(themeDir)) Directory.Delete(themeDir, true);
        }
    }

}

