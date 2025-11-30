using Marky.Rules;
using Xunit;

namespace Marky.Tests.RuleTests;

public class AutoLinkRuleTests
{
    private readonly AutoLinkRule _rule = new();

    [Fact]
    public void AutoLinkRule_AutoLinksHttpUrls()
    {
        var input = "See http://example.com for details.";
        var output = _rule.Apply(input);

        Assert.Contains("<a href=\"http://example.com\"", output);
        Assert.Contains(">http://example.com</a>", output);
    }

    [Fact]
    public void AutoLinkRule_AutoLinksHttpsUrls()
    {
        var input = "Visit https://example.com now.";
        var output = _rule.Apply(input);

        Assert.Contains("<a href=\"https://example.com\"", output);
        Assert.Contains(">https://example.com</a>", output);
    }

    [Fact]
    public void AutoLinkRule_AutoLinksFtpUrls()
    {
        var input = "FTP: ftp://example.com/resource";
        var output = _rule.Apply(input);

        Assert.Contains("<a href=\"ftp://example.com/resource\"", output);
        Assert.Contains(">ftp://example.com/resource</a>", output);
    }

    [Fact]
    public void AutoLinkRule_WwwPrefixedUrls_AreLinked()
    {
        var input = "Site: www.example.com!";
        var output = _rule.Apply(input);

        Assert.Contains("<a href=\"http://www.example.com\"", output);
        Assert.Contains(">www.example.com</a>", output);
    }

    [Fact]
    public void AutoLinkRule_TrailingPunctuation_NotIncluded()
    {
        var input = "Check https://example.com.";
        var output = _rule.Apply(input);

        Assert.Contains("<a href=\"https://example.com\"", output);
        Assert.Contains(">https://example.com</a>.", output); // note '.' after link
    }

    [Fact]
    public void AutoLinkRule_IgnoreUrlsInCodeSpans()
    {
        var input = "This is code: `http://example.com`.";
        var output = _rule.Apply(input);

        // Inside backticks should remain plain
        Assert.Contains("`http://example.com`", output);
        Assert.DoesNotContain("<a href=\"http://example.com\"", output);
    }

    [Fact]
    public void AutoLinkRule_DoNotDoubleWrapExistingMarkdownLinks()
    {
        // In a real pipeline this should run after LinkRule, but this test ensures
        // we don't eagerly wrap things that already look like HTML anchors.
        var input = "<a href=\"https://example.com\">https://example.com</a>";
        var output = _rule.Apply(input);

        // No nested anchors
        Assert.Equal(input, output);
    }

    [Fact]
    public void AutoLinkRule_CanBeDisabled()
    {
        var rule = new AutoLinkRule { AutoLinkEnabled = false };
        var input = "http://example.com";
        var output = rule.Apply(input);

        Assert.Equal(input, output);
    }

    [Fact]
    public void AutoLinkRule_TargetBlankAndRelAttributes()
    {
        var rule = new AutoLinkRule
        {
            AutoLinkEnabled = true,
            AutoLinkOpenInNewTab = true,
            AutoLinkAddRelNoopener = true
        };

        var input = "http://example.com";
        var output = rule.Apply(input);

        Assert.Contains("href=\"http://example.com\"", output);
        Assert.Contains("target=\"_blank\"", output);
        Assert.Contains("rel=\"noopener noreferrer\"", output);
    }
}
