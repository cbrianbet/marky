using Marky.Utils;
using Moq;
using Xunit;

namespace Marky.Tests;

public class IncludeProcessorTests
{
    private readonly Mock<IContentLoader> _mockLoader;
    private readonly IncludeProcessor _processor;

    public IncludeProcessorTests()
    {
        _mockLoader = new Mock<IContentLoader>();
        _processor = new IncludeProcessor(_mockLoader.Object);
    }

    [Fact]
    public void Process_ShouldReturnOriginalContent_WhenNoIncludesPresent()
    {
        // Arrange
        var content = "# Hello World\nThis is a test.";
        var basePath = "/root/main.md";

        // Act
        var result = _processor.Process(content, basePath);

        // Assert
        Assert.Equal(content, result);
    }

    [Fact]
    public void Process_ShouldReplaceInclude_WhenFileExists()
    {
        // Arrange
        var mainContent = "Header\n{{include: chapter1.md}}\nFooter";
        var chapter1Content = "## Chapter 1\nContent of chapter 1.";
        var basePath = "/root/main.md";
        var chapter1Path = Path.GetFullPath("/root/chapter1.md");

        _mockLoader.Setup(l => l.Exists(chapter1Path)).Returns(true);
        _mockLoader.Setup(l => l.ReadAllText(chapter1Path)).Returns(chapter1Content);

        // Act
        var result = _processor.Process(mainContent, basePath);

        // Assert
        Assert.Contains("Header", result);
        Assert.Contains("## Chapter 1", result);
        Assert.Contains("Content of chapter 1.", result);
        Assert.Contains("Footer", result);
        Assert.DoesNotContain("{{include:", result);
    }

    [Fact]
    public void Process_ShouldHandleNestedIncludes()
    {
        // Arrange
        var mainContent = "{{include: level1.md}}";
        var level1Content = "Level 1\n{{include: level2.md}}";
        var level2Content = "Level 2";

        var basePath = "/root/main.md";
        var level1Path = Path.GetFullPath("/root/level1.md");
        var level2Path = Path.GetFullPath("/root/level2.md");

        _mockLoader.Setup(l => l.Exists(level1Path)).Returns(true);
        _mockLoader.Setup(l => l.ReadAllText(level1Path)).Returns(level1Content);

        _mockLoader.Setup(l => l.Exists(level2Path)).Returns(true);
        _mockLoader.Setup(l => l.ReadAllText(level2Path)).Returns(level2Content);

        // Act
        var result = _processor.Process(mainContent, basePath);

        // Assert
        Assert.Contains("Level 1", result);
        Assert.Contains("Level 2", result);
    }

    [Fact]
    public void Process_ShouldDetectCircularDependencies()
    {
        // Arrange
        var fileAContent = "File A\n{{include: fileB.md}}";
        var fileBContent = "File B\n{{include: fileA.md}}"; // Cycle back to A

        var basePath = "/root/fileA.md";
        var fileAPath = Path.GetFullPath("/root/fileA.md");
        var fileBPath = Path.GetFullPath("/root/fileB.md");

        _mockLoader.Setup(l => l.Exists(fileBPath)).Returns(true);
        _mockLoader.Setup(l => l.ReadAllText(fileBPath)).Returns(fileBContent);
        
        _mockLoader.Setup(l => l.Exists(fileAPath)).Returns(true);
        _mockLoader.Setup(l => l.ReadAllText(fileAPath)).Returns(fileAContent);

        // Act
        var result = _processor.Process(fileAContent, basePath);

        // Assert
        Assert.Contains("File A", result);
        Assert.Contains("File B", result);
        Assert.Contains("Error: Circular dependency detected", result);
    }

    [Fact]
    public void Process_ShouldHandleMissingFilesGracefully()
    {
        // Arrange
        var content = "Start\n{{include: missing.md}}\nEnd";
        var basePath = "/root/main.md";
        var missingPath = Path.GetFullPath("/root/missing.md");

        _mockLoader.Setup(l => l.Exists(missingPath)).Returns(false);

        // Act
        var result = _processor.Process(content, basePath);

        // Assert
        Assert.Contains("Start", result);
        Assert.Contains("Error: Included file not found", result);
        Assert.Contains("End", result);
    }

    [Fact]
    public void Process_ShouldResolveRelativePathsCorrectly()
    {
        // Arrange: /root/main.md includes subdir/sub.md, which includes nested.md (inside subdir)
        var mainContent = "{{include: subdir/sub.md}}";
        var subContent = "Sub content\n{{include: nested.md}}";
        var nestedContent = "Nested content";

        var basePath = "/root/main.md";
        var subPath = Path.GetFullPath("/root/subdir/sub.md");
        var nestedPath = Path.GetFullPath("/root/subdir/nested.md"); // Relative to sub.md

        _mockLoader.Setup(l => l.Exists(subPath)).Returns(true);
        _mockLoader.Setup(l => l.ReadAllText(subPath)).Returns(subContent);

        _mockLoader.Setup(l => l.Exists(nestedPath)).Returns(true);
        _mockLoader.Setup(l => l.ReadAllText(nestedPath)).Returns(nestedContent);

        // Act
        var result = _processor.Process(mainContent, basePath);

        // Assert
        Assert.Contains("Sub content", result);
        Assert.Contains("Nested content", result);
    }
}
