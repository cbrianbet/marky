using Marky.Rules;
using Xunit;

namespace Marky.Tests.RuleTests;

public class DefinitionListRuleTest
{
    [Fact]
    public void SingleTermMultipleDefinitions_AllDefinitionsCollected()
    {
        var input = new List<string?>
        {
            "Apple",
            ": A fruit.",
            ": Can be red or green."
        };

        var result = DefinitionListRule.ProcessDefinitionLists(input);

        Assert.Equal(input.Count, result.Count);

        var dl = result[0];
        Assert.StartsWith("<dl>", dl);
        Assert.Contains("<dt>Apple</dt>", dl);
        Assert.Contains("<dd>A fruit.</dd>", dl);
        Assert.Contains("<dd>Can be red or green.</dd>", dl);
        Assert.EndsWith("</dl>", dl);

        Assert.Equal(string.Empty, result[1]);
        Assert.Equal(string.Empty, result[2]);
    }

    [Fact]
    public void TermWithoutDefinitions_IsUnchanged()
    {
        var input = new List<string?>
        {
            "Just text",
            "Another line"
        };

        var result = DefinitionListRule.ProcessDefinitionLists(input);

        Assert.Equal(input, result);
    }

    [Fact]
    public void ContinuousTerms_AreGroupedIntoSingleBlock()
    {
        var input = new List<string?>
        {
            "Term A",
            ": A1",
            ": A2",
            "Term B",
            ": B1",
            "Term C",
            ": C1",
        };

        var result = DefinitionListRule.ProcessDefinitionLists(input);

        Assert.Equal(input.Count, result.Count);

        var dl = result[0];
        Assert.StartsWith("<dl>", dl);
        Assert.Contains("<dt>Term A</dt>", dl);
        Assert.Contains("<dd>A1</dd>", dl);
        Assert.Contains("<dd>A2</dd>", dl);
        Assert.Contains("<dt>Term B</dt>", dl);
        Assert.Contains("<dd>B1</dd>", dl);
        Assert.Contains("<dt>Term C</dt>", dl);
        Assert.Contains("<dd>C1</dd>", dl);
        Assert.EndsWith("</dl>", dl);

        for (int i = 1; i < input.Count; i++)
            Assert.Equal(string.Empty, result[i]);
    }

}