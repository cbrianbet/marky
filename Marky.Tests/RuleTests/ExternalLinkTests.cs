using System.Text.RegularExpressions;
using Marky.Rules;
using Xunit;

namespace Marky.Tests.RuleTests;

public class ExternalLinkTests
{
    /// <summary>
    /// Verifies that the result contains a properly formatted anchor tag with the expected attributes.
    /// Uses regex to ensure attributes are within the &lt;a&gt; tag, not in link text.
    /// </summary>
    private void AssertLinkHasAttributes(string result, string url, string linkText, bool shouldHaveTarget, bool shouldHaveRel)
    {
        // Match the complete anchor tag to ensure attributes are in the right place
        var pattern = $@"<a\s+href=""{Regex.Escape(url)}""[^>]*>{Regex.Escape(linkText)}</a>";
        var match = Regex.Match(result, pattern, RegexOptions.IgnoreCase);
        
        Assert.True(match.Success, $"Expected to find anchor tag with href=\"{url}\" and text=\"{linkText}\". Got: {result}");
        
        var tagContent = match.Value;
        
        if (shouldHaveTarget)
        {
            // Verify target="_blank" appears in the tag attributes (before the closing >)
            var targetPattern = @"target\s*=\s*""_blank""";
            Assert.True(Regex.IsMatch(tagContent, targetPattern, RegexOptions.IgnoreCase),
                $"Expected target=\"_blank\" in anchor tag. Got: {tagContent}");
        }
        else
        {
            // Verify target="_blank" does NOT appear in the tag
            var targetPattern = @"target\s*=\s*""_blank""";
            Assert.False(Regex.IsMatch(tagContent, targetPattern, RegexOptions.IgnoreCase),
                $"Did not expect target=\"_blank\" in anchor tag. Got: {tagContent}");
        }
        
        if (shouldHaveRel)
        {
            // Verify rel="noopener noreferrer" appears in the tag attributes
            var relPattern = @"rel\s*=\s*""noopener\s+noreferrer""";
            Assert.True(Regex.IsMatch(tagContent, relPattern, RegexOptions.IgnoreCase),
                $"Expected rel=\"noopener noreferrer\" in anchor tag. Got: {tagContent}");
        }
        else
        {
            // Verify rel="noopener noreferrer" does NOT appear in the tag
            var relPattern = @"rel\s*=\s*""noopener\s+noreferrer""";
            Assert.False(Regex.IsMatch(tagContent, relPattern, RegexOptions.IgnoreCase),
                $"Did not expect rel=\"noopener noreferrer\" in anchor tag. Got: {tagContent}");
        }
    }

    [Fact]
    public void LinkRule_ShouldAddTargetBlankAndRelToHttpLinks_WhenEnabled()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[External Link](http://example.com)";
        var result = rule.Apply(markdown);
        
        // Verify complete structure with attributes in the correct position
        AssertLinkHasAttributes(result, "http://example.com", "External Link", shouldHaveTarget: true, shouldHaveRel: true);
        
        // Also verify the link text is preserved
        Assert.Contains(">External Link<", result);
    }

    [Fact]
    public void LinkRule_ShouldAddTargetBlankAndRelToHttpsLinks_WhenEnabled()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[Secure Link](https://example.com/page)";
        var result = rule.Apply(markdown);
        
        AssertLinkHasAttributes(result, "https://example.com/page", "Secure Link", shouldHaveTarget: true, shouldHaveRel: true);
    }

    [Fact]
    public void LinkRule_ShouldAddTargetBlankAndRelToProtocolRelativeLinks_WhenEnabled()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[Protocol Relative](//example.com/resource)";
        var result = rule.Apply(markdown);
        
        AssertLinkHasAttributes(result, "//example.com/resource", "Protocol Relative", shouldHaveTarget: true, shouldHaveRel: true);
    }

    [Fact]
    public void LinkRule_ShouldNotAddTargetBlankToInternalLinks_WhenEnabled()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[Internal Link](/path/to/page)";
        var result = rule.Apply(markdown);
        
        AssertLinkHasAttributes(result, "/path/to/page", "Internal Link", shouldHaveTarget: false, shouldHaveRel: false);
    }

    [Fact]
    public void LinkRule_ShouldNotAddTargetBlankToRelativeLinks_WhenEnabled()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[Relative Link](./page.html)";
        var result = rule.Apply(markdown);
        
        AssertLinkHasAttributes(result, "./page.html", "Relative Link", shouldHaveTarget: false, shouldHaveRel: false);
    }

    [Fact]
    public void LinkRule_ShouldNotAddTargetBlankToExternalLinks_WhenDisabled()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: false);
        
        var markdown = "[External Link](https://example.com)";
        var result = rule.Apply(markdown);
        
        AssertLinkHasAttributes(result, "https://example.com", "External Link", shouldHaveTarget: false, shouldHaveRel: false);
    }

    [Fact]
    public void LinkRule_ShouldRespectUserSpecifiedTargetAttribute()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[External Link](https://example.com){target=\"_self\"}";
        var result = rule.Apply(markdown);
        
        // Verify user-specified target is used, not _blank
        var pattern = @"<a\s+href=""https://example\.com""[^>]*>External Link</a>";
        var match = Regex.Match(result, pattern, RegexOptions.IgnoreCase);
        Assert.True(match.Success, $"Expected anchor tag. Got: {result}");
        
        var tagContent = match.Value;
        // Should have user-specified target
        Assert.True(Regex.IsMatch(tagContent, @"target\s*=\s*""_self""", RegexOptions.IgnoreCase),
            $"Expected target=\"_self\" in tag. Got: {tagContent}");
        // Should NOT have target="_blank"
        Assert.False(Regex.IsMatch(tagContent, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
            $"Did not expect target=\"_blank\" in tag. Got: {tagContent}");
        // Should still add rel for security
        Assert.True(Regex.IsMatch(tagContent, @"rel\s*=\s*""noopener\s+noreferrer""", RegexOptions.IgnoreCase),
            $"Expected rel=\"noopener noreferrer\" in tag. Got: {tagContent}");
    }

    [Fact]
    public void LinkRule_ShouldRespectUserSpecifiedRelAttribute()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[External Link](https://example.com){rel=\"nofollow\"}";
        var result = rule.Apply(markdown);
        
        // Verify user-specified rel is used, not noopener noreferrer
        var pattern = @"<a\s+href=""https://example\.com""[^>]*>External Link</a>";
        var match = Regex.Match(result, pattern, RegexOptions.IgnoreCase);
        Assert.True(match.Success, $"Expected anchor tag. Got: {result}");
        
        var tagContent = match.Value;
        // Should have user-specified rel
        Assert.True(Regex.IsMatch(tagContent, @"rel\s*=\s*""nofollow""", RegexOptions.IgnoreCase),
            $"Expected rel=\"nofollow\" in tag. Got: {tagContent}");
        // Should NOT have rel="noopener noreferrer"
        Assert.False(Regex.IsMatch(tagContent, @"rel\s*=\s*""noopener\s+noreferrer""", RegexOptions.IgnoreCase),
            $"Did not expect rel=\"noopener noreferrer\" in tag. Got: {tagContent}");
        // Should still add target="_blank"
        Assert.True(Regex.IsMatch(tagContent, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
            $"Expected target=\"_blank\" in tag. Got: {tagContent}");
    }

    [Fact]
    public void LinkRule_ShouldHandleMixedInternalAndExternalLinks()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "Visit [internal](/page) or [external](https://example.com) links.";
        var result = rule.Apply(markdown);
        
        // Internal link should not have target="_blank"
        AssertLinkHasAttributes(result, "/page", "internal", shouldHaveTarget: false, shouldHaveRel: false);
        
        // External link should have target="_blank" and rel
        AssertLinkHasAttributes(result, "https://example.com", "external", shouldHaveTarget: true, shouldHaveRel: true);
    }

    [Fact]
    public void LinkRule_ShouldHandleEmptyOrWhitespaceUrls()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[Link]()";
        var result = rule.Apply(markdown);
        
        // Should not crash and should not add target="_blank" to empty URLs
        AssertLinkHasAttributes(result, "", "Link", shouldHaveTarget: false, shouldHaveRel: false);
        
        // Verify it's a valid anchor tag
        var pattern = @"<a\s+href=""""[^>]*>Link</a>";
        Assert.True(Regex.IsMatch(result, pattern, RegexOptions.IgnoreCase),
            $"Expected valid anchor tag with empty href. Got: {result}");
    }

    [Fact]
    public void LinkRule_ShouldHandleCaseInsensitiveProtocols()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[Link](HTTP://EXAMPLE.COM)";
        var result = rule.Apply(markdown);
        
        // Should detect HTTP:// as external (case insensitive)
        // Note: URL case is preserved, but protocol detection is case-insensitive
        AssertLinkHasAttributes(result, "HTTP://EXAMPLE.COM", "Link", shouldHaveTarget: true, shouldHaveRel: true);
    }

    [Fact]
    public void LinkRule_ShouldPreserveExistingBehaviorForMdLinkRewriting()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: true, openExternalLinksInNewTab: true);
        
        var markdown = "[Link](page.md)";
        var result = rule.Apply(markdown);
        
        // Should rewrite .md to .html
        AssertLinkHasAttributes(result, "page.html", "Link", shouldHaveTarget: false, shouldHaveRel: false);
        
        // Verify .md was rewritten to .html
        Assert.Contains("href=\"page.html\"", result);
        Assert.DoesNotContain("href=\"page.md\"", result);
    }

    [Fact]
    public void LinkRule_ShouldHandleComplexExternalUrlWithQueryParams()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "[Link](https://example.com/path?param=value&other=123#fragment)";
        var result = rule.Apply(markdown);
        
        var url = "https://example.com/path?param=value&other=123#fragment";
        AssertLinkHasAttributes(result, url, "Link", shouldHaveTarget: true, shouldHaveRel: true);
    }

    [Fact]
    public void LinkRule_ShouldNotMatchAttributeStringsInLinkText()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        // Link text contains the attribute strings - should not cause false positives
        var markdown = "[Click target=\"_blank\" here](http://example.com)";
        var result = rule.Apply(markdown);
        
        // The link text should be preserved as-is
        Assert.Contains(">Click target=\"_blank\" here<", result);
        
        // But target="_blank" should still be added as an attribute (not in text)
        var pattern = @"<a\s+href=""http://example\.com""[^>]*>Click target=""_blank"" here</a>";
        var match = Regex.Match(result, pattern, RegexOptions.IgnoreCase);
        Assert.True(match.Success, $"Expected anchor tag. Got: {result}");
        
        // Verify target="_blank" appears as an attribute (before >), not just in text
        var tagContent = match.Value;
        // Find the position of the closing >
        var closingBracketIndex = tagContent.IndexOf('>');
        var attributesPart = tagContent.Substring(0, closingBracketIndex);
        var textPart = tagContent.Substring(closingBracketIndex);
        
        // target="_blank" should be in attributes, not just in text
        Assert.True(Regex.IsMatch(attributesPart, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
            $"Expected target=\"_blank\" in attributes section. Attributes: {attributesPart}");
    }

    [Fact]
    public void LinkRule_ShouldHandleMultipleExternalLinksInSameText()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        var markdown = "Visit [first](https://site1.com) and [second](https://site2.com) links.";
        var result = rule.Apply(markdown);
        
        // Both external links should have target="_blank" and rel
        AssertLinkHasAttributes(result, "https://site1.com", "first", shouldHaveTarget: true, shouldHaveRel: true);
        AssertLinkHasAttributes(result, "https://site2.com", "second", shouldHaveTarget: true, shouldHaveRel: true);
    }

    [Fact]
    public void LinkRule_ShouldHandleLinkWithWhitespaceInUrl()
    {
        var rule = new LinkRule();
        rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: true);
        
        // URLs with leading/trailing whitespace - the href will preserve whitespace but detection should still work
        var markdown = "[Link](  https://example.com  )";
        var result = rule.Apply(markdown);
        
        // The href will contain the whitespace, but IsExternalLink trims it for detection
        // So it should still be detected as external and get attributes
        var pattern = @"<a\s+href=""\s*https://example\.com\s*""[^>]*>Link</a>";
        var match = Regex.Match(result, pattern, RegexOptions.IgnoreCase);
        Assert.True(match.Success, $"Expected anchor tag with whitespace in href. Got: {result}");
        
        var tagContent = match.Value;
        // Should have target="_blank" and rel even though href has whitespace
        Assert.True(Regex.IsMatch(tagContent, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
            $"Expected target=\"_blank\" in tag. Got: {tagContent}");
        Assert.True(Regex.IsMatch(tagContent, @"rel\s*=\s*""noopener\s+noreferrer""", RegexOptions.IgnoreCase),
            $"Expected rel=\"noopener noreferrer\" in tag. Got: {tagContent}");
    }

    [Fact]
    public void LinkRule_ShouldDefaultToDisabledForProgrammaticUse()
    {
        // Arrange: Create LinkRule without calling Configure() - this tests programmatic use default
        var rule = new LinkRule();
        
        // Act
        var markdown = "[External Link](https://example.com)";
        var result = rule.Apply(markdown);
        
        // Assert: External links should NOT have target="_blank" by default (backward compatibility)
        AssertLinkHasAttributes(result, "https://example.com", "External Link", shouldHaveTarget: false, shouldHaveRel: false);
    }
}

