using Marky.Rules;
using Xunit;

namespace Marky.Tests.RuleTests;

public class CollapsibleSectionRuleTests
{
    private readonly CollapsibleSectionRule _rule = new();

    [Fact]
    public void IsCollapsibleStart_WithValidSyntax_ReturnsTrue()
    {
        Assert.True(CollapsibleSectionRule.IsCollapsibleStart("+++ Title"));
        Assert.True(CollapsibleSectionRule.IsCollapsibleStart("+++"));
    }

    [Fact]
    public void ExtractTitle_WithTitle_ReturnsTitle()
    {
        Assert.Equal("FAQ", CollapsibleSectionRule.ExtractTitle("+++ FAQ"));
        Assert.Equal("Multiple Word Title", CollapsibleSectionRule.ExtractTitle("+++ Multiple Word Title"));
        Assert.Equal("Details", CollapsibleSectionRule.ExtractTitle("+++"));  // Empty title returns "Details"
        Assert.Equal("Details", CollapsibleSectionRule.ExtractTitle("+++ ")); // Whitespace title returns "Details"
    }

    [Fact]
    public void Apply_ReturnsOriginalMarkdown()
    {
        var markdown = "+++ Test";
        var result = _rule.Apply(markdown);
        Assert.Equal(markdown, result);
    }
}