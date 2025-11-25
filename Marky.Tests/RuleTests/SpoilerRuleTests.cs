using Marky.Rules;
using Xunit;

namespace Marky.Tests.RuleTests;

public class SpoilerRuleTests
{
    private readonly SpoilerRule _spoilerRule = new();

    [Fact]
    public void Apply_WithSingleSpoiler_ConvertsToSpanTag()
    {
        // Arrange
        var markdown = "The answer is ||42||";

        // Act
        var result = _spoilerRule.Apply(markdown);

        // Assert
        Assert.Equal("The answer is <span class=\"spoiler\">42</span>", result);
    }

    [Fact]
    public void Apply_WithMultipleSpoilers_ConvertsAll()
    {
        // Arrange
        var markdown = "||First|| and ||Second|| spoiler";

        // Act
        var result = _spoilerRule.Apply(markdown);

        // Assert
        Assert.Equal("<span class=\"spoiler\">First</span> and <span class=\"spoiler\">Second</span> spoiler", result);
    }

    [Fact]
    public void Apply_WithNoSpoilers_ReturnsOriginalText()
    {
        // Arrange
        var markdown = "This has no spoilers";

        // Act
        var result = _spoilerRule.Apply(markdown);

        // Assert
        Assert.Equal("This has no spoilers", result);
    }


    [Fact]
    public void Apply_WithNestedPipes_PreservesContent()
    {
        // Arrange
        var markdown = "This has ||content with|pipes|| inside";

        // Act
        var result = _spoilerRule.Apply(markdown);

        // Assert - Now correctly handles pipes inside spoiler content
        Assert.Equal("This has <span class=\"spoiler\">content with|pipes</span> inside", result);
    }

    [Fact]
    public void Apply_WithEmptySpoiler_HandlesGracefully()
    {
        // Arrange
        var markdown = "Empty |||| spoiler";

        // Act
        var result = _spoilerRule.Apply(markdown);

        // Assert
        Assert.Equal("Empty <span class=\"spoiler\"></span> spoiler", result);
    }

    [Fact]
    public void Apply_WithSpecialCharacters_PreservesThem()
    {
        // Arrange
        var markdown = "Spoiler with **bold** ||**bold spoiler**||";

        // Act
        var result = _spoilerRule.Apply(markdown);

        // Assert
        Assert.Equal("Spoiler with **bold** <span class=\"spoiler\">**bold spoiler**</span>", result);
    }
}