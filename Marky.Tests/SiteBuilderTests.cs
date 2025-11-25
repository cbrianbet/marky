using Marky;
using Xunit;

namespace Marky.Tests;

public class SiteBuilderTests
{
    [Fact]
    public void Build_ShouldGenerateSiteStructure_AndRewriteLinks()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), "MarkySSGTest_" + Guid.NewGuid());
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        Directory.CreateDirectory(Path.Combine(inputDir, "subdir"));

        // Create files
        File.WriteAllText(Path.Combine(inputDir, "index.md"), "# Home\n[Link to page](subdir/page.md)");
        File.WriteAllText(Path.Combine(inputDir, "subdir", "page.md"), "# Page\n[Back to home](../index.md)");
        File.WriteAllText(Path.Combine(inputDir, "style.css"), "body { color: red; }"); // Asset

        var builder = new SiteBuilder(inputDir, outputDir, null, copyAssets: true, preserveLineBreaks: false);

        try
        {
            // Act
            builder.Build();

            // Assert
            Assert.True(File.Exists(Path.Combine(outputDir, "index.html")));
            Assert.True(File.Exists(Path.Combine(outputDir, "subdir", "page.html")));
            Assert.True(File.Exists(Path.Combine(outputDir, "style.css")));

            var indexContent = File.ReadAllText(Path.Combine(outputDir, "index.html"));
            Assert.Contains("<a href=\"subdir/page.html\">Link to page</a>", indexContent);
            Assert.Contains("sidebar", indexContent); // Check for nav injection

            var pageContent = File.ReadAllText(Path.Combine(outputDir, "subdir", "page.html"));
            Assert.Contains("<a href=\"../index.html\">Back to home</a>", pageContent);
        }
        finally
        {
            if (Directory.Exists(tempPath)) Directory.Delete(tempPath, true);
        }
    }
}
