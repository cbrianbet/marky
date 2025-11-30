using Marky.Utils;
using Xunit;

namespace Marky.Tests.Utils;

public class HeadingNumbererTests
{
    [Fact]
    public void GetNumber_FirstH1_ReturnsOne()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act
        var result = numberer.GetNumber(1);

        // Assert
        Assert.Equal("1. ", result);
    }

    [Fact]
    public void GetNumber_MultipleH1_IncrementsCorrectly()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act & Assert
        Assert.Equal("1. ", numberer.GetNumber(1));
        Assert.Equal("2. ", numberer.GetNumber(1));
        Assert.Equal("3. ", numberer.GetNumber(1));
    }

    [Fact]
    public void GetNumber_H1ThenH2_GeneratesHierarchicalNumbers()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act & Assert
        Assert.Equal("1. ", numberer.GetNumber(1));       // 1. Introduction
        Assert.Equal("1.1. ", numberer.GetNumber(2));     // 1.1 Background
        Assert.Equal("1.2. ", numberer.GetNumber(2));     // 1.2 Goals
        Assert.Equal("2. ", numberer.GetNumber(1));       // 2. Implementation
    }

    [Fact]
    public void GetNumber_DeeplyNested_GeneratesFullHierarchy()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act & Assert
        Assert.Equal("1. ", numberer.GetNumber(1));           // h1
        Assert.Equal("1.1. ", numberer.GetNumber(2));         // h2
        Assert.Equal("1.1.1. ", numberer.GetNumber(3));       // h3
        Assert.Equal("1.1.1.1. ", numberer.GetNumber(4));     // h4
        Assert.Equal("1.1.1.2. ", numberer.GetNumber(4));     // h4 again
        Assert.Equal("1.1.2. ", numberer.GetNumber(3));       // back to h3
        Assert.Equal("1.2. ", numberer.GetNumber(2));         // back to h2
    }

    [Fact]
    public void GetNumber_WithStartLevel2_IgnoresH1()
    {
        // Arrange
        var numberer = new HeadingNumberer(startLevel: 2);

        // Act & Assert
        Assert.Null(numberer.GetNumber(1));  // h1 ignored
        Assert.Equal("1. ", numberer.GetNumber(2));       // h2 is now "1."
        Assert.Equal("1.1. ", numberer.GetNumber(3));     // h3 is "1.1"
        Assert.Equal("2. ", numberer.GetNumber(2));       // next h2
    }

    [Fact]
    public void GetNumber_WithMaxDepth2_LimitsNesting()
    {
        // Arrange
        var numberer = new HeadingNumberer(maxDepth: 2);

        // Act & Assert
        Assert.Equal("1. ", numberer.GetNumber(1));       // 1.
        Assert.Equal("1.1. ", numberer.GetNumber(2));     // 1.1
        Assert.Equal("1.1. ", numberer.GetNumber(3));     // Still 1.1 (depth limited)
        Assert.Equal("1.2. ", numberer.GetNumber(2));     // 1.2
    }

    [Fact]
    public void GetNumber_WithCustomFormat_AppliesFormat()
    {
        // Arrange
        var numberer = new HeadingNumberer(format: "Section {0} - ");

        // Act
        var result = numberer.GetNumber(1);

        // Assert
        Assert.Equal("Section 1 - ", result);
    }

    [Fact]
    public void GetNumber_InvalidLevel_ReturnsNull()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act & Assert
        Assert.Null(numberer.GetNumber(0));
        Assert.Null(numberer.GetNumber(7));
        Assert.Null(numberer.GetNumber(-1));
    }

    [Fact]
    public void Reset_ClearsAllCounters()
    {
        // Arrange
        var numberer = new HeadingNumberer();
        numberer.GetNumber(1);
        numberer.GetNumber(2);
        numberer.GetNumber(1);

        // Act
        numberer.Reset();

        // Assert
        Assert.Equal("1. ", numberer.GetNumber(1));
    }

    [Fact]
    public void GetNumberParts_ReturnsCorrectParts()
    {
        // Arrange
        var numberer = new HeadingNumberer();
        numberer.GetNumber(1);  // 1
        numberer.GetNumber(2);  // 1.1
        numberer.GetNumber(3);  // 1.1.1

        // Act
        var parts = numberer.GetNumberParts(3);

        // Assert
        Assert.Equal(new[] { 1, 1, 1 }, parts);
    }

    [Fact]
    public void GetNumberParts_WithStartLevel_ReturnsCorrectParts()
    {
        // Arrange
        var numberer = new HeadingNumberer(startLevel: 2);
        numberer.GetNumber(2);  // 1
        numberer.GetNumber(3);  // 1.1

        // Act
        var parts = numberer.GetNumberParts(3);

        // Assert
        Assert.Equal(new[] { 1, 1 }, parts);
    }

    [Fact]
    public void GetNumberParts_BelowStartLevel_ReturnsEmpty()
    {
        // Arrange
        var numberer = new HeadingNumberer(startLevel: 2);

        // Act
        var parts = numberer.GetNumberParts(1);

        // Assert
        Assert.Empty(parts);
    }

    [Fact]
    public void PeekNextNumber_DoesNotAdvanceCounters()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act
        var peek1 = numberer.PeekNextNumber(1);
        var peek2 = numberer.PeekNextNumber(1);
        var actual = numberer.GetNumber(1);

        // Assert
        Assert.Equal("1. ", peek1);
        Assert.Equal("1. ", peek2);  // Still 1 because peek doesn't advance
        Assert.Equal("1. ", actual);  // First actual call gets 1
    }

    [Fact]
    public void GetNumber_BackToHigherLevel_ResetsDeeper()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act & Assert
        Assert.Equal("1. ", numberer.GetNumber(1));
        Assert.Equal("1.1. ", numberer.GetNumber(2));
        Assert.Equal("1.1.1. ", numberer.GetNumber(3));
        Assert.Equal("2. ", numberer.GetNumber(1));       // Back to h1
        Assert.Equal("2.1. ", numberer.GetNumber(2));     // h2 resets to .1
        Assert.Equal("2.1.1. ", numberer.GetNumber(3));   // h3 resets to .1
    }

    [Fact]
    public void GetNumber_AllLevels_WorksCorrectly()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act & Assert - Traverse through all 6 levels
        Assert.Equal("1. ", numberer.GetNumber(1));
        Assert.Equal("1.1. ", numberer.GetNumber(2));
        Assert.Equal("1.1.1. ", numberer.GetNumber(3));
        Assert.Equal("1.1.1.1. ", numberer.GetNumber(4));
        Assert.Equal("1.1.1.1.1. ", numberer.GetNumber(5));
        Assert.Equal("1.1.1.1.1.1. ", numberer.GetNumber(6));
    }

    [Fact]
    public void Constructor_ClampsInvalidStartLevel()
    {
        // Arrange & Act
        var lowNumberer = new HeadingNumberer(startLevel: 0);
        var highNumberer = new HeadingNumberer(startLevel: 10);

        // Assert - Should clamp to valid range
        Assert.Equal("1. ", lowNumberer.GetNumber(1));    // Clamped to 1
        Assert.Null(highNumberer.GetNumber(1));           // Clamped to 6, so h1 ignored
        Assert.Equal("1. ", highNumberer.GetNumber(6));   // h6 works
    }

    [Fact]
    public void Constructor_ClampsInvalidMaxDepth()
    {
        // Arrange & Act
        var lowNumberer = new HeadingNumberer(maxDepth: 0);
        var highNumberer = new HeadingNumberer(maxDepth: 10);

        // Assert
        // maxDepth clamped to 1
        Assert.Equal("1. ", lowNumberer.GetNumber(1));
        Assert.Equal("1. ", lowNumberer.GetNumber(2));  // Depth limited

        // maxDepth clamped to 6 - build up levels properly
        Assert.Equal("1. ", highNumberer.GetNumber(1));
        Assert.Equal("1.1. ", highNumberer.GetNumber(2));
        Assert.Equal("1.1.1. ", highNumberer.GetNumber(3));
        Assert.Equal("1.1.1.1. ", highNumberer.GetNumber(4));
        Assert.Equal("1.1.1.1.1. ", highNumberer.GetNumber(5));
        Assert.Equal("1.1.1.1.1.1. ", highNumberer.GetNumber(6));
    }

    [Fact]
    public void GetNumber_SkippingLevels_HandlesGracefully()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act & Assert - Skip h2, go directly to h3
        Assert.Equal("1. ", numberer.GetNumber(1));
        Assert.Equal("1.0.1. ", numberer.GetNumber(3));  // h2 counter is 0
    }

    [Fact]
    public void Integration_TypicalDocumentFlow()
    {
        // Arrange
        var numberer = new HeadingNumberer();

        // Act & Assert - Simulate a typical document structure
        Assert.Equal("1. ", numberer.GetNumber(1));       // # Introduction
        Assert.Equal("1.1. ", numberer.GetNumber(2));     // ## Background
        Assert.Equal("1.2. ", numberer.GetNumber(2));     // ## Goals
        Assert.Equal("2. ", numberer.GetNumber(1));       // # Implementation
        Assert.Equal("2.1. ", numberer.GetNumber(2));     // ## Architecture
        Assert.Equal("2.1.1. ", numberer.GetNumber(3));   // ### Components
        Assert.Equal("2.1.2. ", numberer.GetNumber(3));   // ### Interfaces
        Assert.Equal("2.2. ", numberer.GetNumber(2));     // ## Testing
        Assert.Equal("3. ", numberer.GetNumber(1));       // # Conclusion
    }

    [Fact]
    public void GetNumber_WithBracketFormat_WorksCorrectly()
    {
        // Arrange
        var numberer = new HeadingNumberer(format: "[{0}] ");

        // Act & Assert
        Assert.Equal("[1] ", numberer.GetNumber(1));
        Assert.Equal("[1.1] ", numberer.GetNumber(2));
    }
}

