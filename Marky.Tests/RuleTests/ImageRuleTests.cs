using Xunit;
using Marky.Rules;
using System.IO;
using Marky;

namespace Marky.Tests.RuleTests;

public class ImageRuleTests
{
    [Fact]
    public void Apply_WhenCopyAssetsIsFalse_DoesNotCopyFileAndReturnsOriginalSrc()
    {
        // Arrange
        var rule = new ImageRule();
        var markdown = "![alt text](./local/image.png)";
        var expected = "<img src=\"./local/image.png\" alt=\"alt text\">";

        // Act
        var result = rule.Apply(markdown);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Apply_WhenCopyAssetsIsTrueAndPathIsRemote_DoesNotCopyFileAndReturnsOriginalSrc()
    {
        // Arrange
        var rule = new ImageRule();
        rule.Configure(true, "/input", "/output");
        var markdown = "![alt text](https://example.com/image.png)";
        var expected = "<img src=\"https://example.com/image.png\" alt=\"alt text\">";

        // Act
        var result = rule.Apply(markdown);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Apply_WhenCopyAssetsIsTrueAndPathIsLocal_CopiesFileAndReturnsNewSrc()
    {
        // Arrange
        var inputDir = Path.Combine(Path.GetTempPath(), "marky-input");
        var outputDir = Path.Combine(Path.GetTempPath(), "marky-output");
        Directory.CreateDirectory(inputDir);
        Directory.CreateDirectory(outputDir);
        var sourceImagePath = Path.Combine(inputDir, "image.png");
        File.WriteAllText(sourceImagePath, "dummy image content");

        var rule = new ImageRule();
        rule.Configure(true, inputDir, outputDir);
        var markdown = "![alt text](./image.png)";
        var expected = "<img src=\"assets/image.png\" alt=\"alt text\">";
        var expectedCopiedImagePath = Path.Combine(outputDir, "assets", "image.png");

        // Act
        var result = rule.Apply(markdown);

        // Assert
        Assert.Equal(expected, result);
        Assert.True(File.Exists(expectedCopiedImagePath));

        // Clean up
        Directory.Delete(inputDir, true);
        Directory.Delete(outputDir, true);
    }
}
