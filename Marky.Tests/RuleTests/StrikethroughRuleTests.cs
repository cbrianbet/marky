using Marky.Rules;
using Xunit;

namespace Marky.Tests.RuleTests;

public class StrikethroughRuleTests
{
    private readonly StrikethroughRule _rule = new();

    [Fact]
    public void StrikethroughRule_ShouldConvertBasicStrikethrough()
    {
        var markdown = "This is ~~struck through~~ text.";
        var expected = "This is <s>struck through</s> text.";
        var result = _rule.Apply(markdown);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("~~one~~ and ~~two~~", "<s>one</s> and <s>two</s>")]
    [InlineData("This is **~~bold and struck~~** text.", "This is **<s>bold and struck</s>** text.")]
    [InlineData("This is ~~**struck and bold**~~ text.", "This is <s>**struck and bold**</s> text.")]
    [InlineData("~~one~~~~two~~", "<s>one</s><s>two</s>")]
    [InlineData("a ~~b~~ `c`", "a <s>b</s> `c`")]
    [InlineData("~~ spaced ~~", "<s> spaced </s>")]
    [InlineData("~~~~", "<s></s>")]
    [InlineData("This should ~~not be struck.", "This should ~~not be struck.")]
    public void StrikethroughRule_ShouldHandleEdgeCases(string markdown, string expected)
    {
        var result = _rule.Apply(markdown);
        Assert.Equal(expected, result);
    }
}
