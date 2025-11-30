using System.Text.RegularExpressions;
using Marky;
using Marky.Tests.TestHelpers;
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

    [Fact]
    public void Build_ShouldAddTargetBlankToExternalLinks_InSiteMode()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), "MarkySSGTest_" + Guid.NewGuid());
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);

        // Create file with external and internal links
        File.WriteAllText(Path.Combine(inputDir, "index.md"), 
            "# Home\n" +
            "Visit [external site](https://example.com) and [internal page](page.md).");

        var builder = new SiteBuilder(inputDir, outputDir, null, copyAssets: false, preserveLineBreaks: false);

        try
        {
            // Act
            builder.Build();

            // Assert
            var indexContent = File.ReadAllText(Path.Combine(outputDir, "index.html"));
            
            // External link should have target="_blank" and rel="noopener noreferrer"
            var externalLinkPattern = @"<a\s+href=""https://example\.com""[^>]*>external site</a>";
            var externalMatch = Regex.Match(indexContent, externalLinkPattern, RegexOptions.IgnoreCase);
            Assert.True(externalMatch.Success, $"Expected external link with href='https://example.com'. Got: {indexContent}");
            
            var externalTag = externalMatch.Value;
            Assert.True(Regex.IsMatch(externalTag, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
                $"Expected target=\"_blank\" in external link. Got: {externalTag}");
            Assert.True(Regex.IsMatch(externalTag, @"rel\s*=\s*""noopener\s+noreferrer""", RegexOptions.IgnoreCase),
                $"Expected rel=\"noopener noreferrer\" in external link. Got: {externalTag}");
            
            // Internal link should be rewritten to .html but NOT have target="_blank"
            Assert.Contains("<a href=\"page.html\">internal page</a>", indexContent);
            var internalLinkPattern = @"<a\s+href=""page\.html""[^>]*>internal page</a>";
            var internalMatch = Regex.Match(indexContent, internalLinkPattern, RegexOptions.IgnoreCase);
            Assert.True(internalMatch.Success);
            Assert.False(Regex.IsMatch(internalMatch.Value, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
                $"Did not expect target=\"_blank\" in internal link. Got: {internalMatch.Value}");
        }
        finally
        {
            if (Directory.Exists(tempPath)) Directory.Delete(tempPath, true);
        }
    }

    [Fact]
    public async Task Build_ShouldGeneratePrevNextNavigation_WhenEnabled()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), "MarkyPrevNextTest_" + Guid.NewGuid());
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        File.WriteAllText(Path.Combine(inputDir, "page1.md"), "# Page 1\nFirst page content");
        File.WriteAllText(Path.Combine(inputDir, "page2.md"), "# Page 2\nSecond page content");
        File.WriteAllText(Path.Combine(inputDir, "page3.md"), "# Page 3\nThird page content");

        var builder = new SiteBuilder(
            inputDir, 
            outputDir, 
            null, 
            copyAssets: false, 
            preserveLineBreaks: false,
            autoGenerateHeaderIds: false,
            enablePrevNext: true
        );

        try
        {
            // Act
            builder.Build();

            // Assert
            var page1Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page1.html"));
            var page2Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page2.html"));
            var page3Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page3.html"));

            // Page 1 should only have next link
            Assert.Contains("page-navigation", page1Content);
            Assert.Contains("page2.html", page1Content);
            Assert.Contains("Page 2", page1Content);

            // Page 2 should have both prev and next links
            Assert.Contains("page-navigation", page2Content);
            Assert.Contains("page1.html", page2Content);
            Assert.Contains("page3.html", page2Content);
            Assert.Contains("Page 1", page2Content);
            Assert.Contains("Page 3", page2Content);

            // Page 3 should only have previous link
            Assert.Contains("page-navigation", page3Content);
            Assert.Contains("page2.html", page3Content);
            Assert.Contains("Page 2", page3Content);
        }
        finally
        {
            if (Directory.Exists(tempPath)) Directory.Delete(tempPath, true);
        }
    }

    [Fact]
    public async Task Build_ShouldNotGeneratePrevNextNavigation_WhenDisabled()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), "MarkyNoPrevNextTest_" + Guid.NewGuid());
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        File.WriteAllText(Path.Combine(inputDir, "page1.md"), "# Page 1");
        File.WriteAllText(Path.Combine(inputDir, "page2.md"), "# Page 2");

        var builder = new SiteBuilder(
            inputDir, 
            outputDir, 
            null, 
            copyAssets: false, 
            preserveLineBreaks: false,
            autoGenerateHeaderIds: false,
            enablePrevNext: false
        );

        try
        {
            // Act
            builder.Build();

            // Assert
            var page1Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page1.html"));
            var page2Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page2.html"));

            Assert.DoesNotContain("page-navigation", page1Content);
            Assert.DoesNotContain("page-navigation", page2Content);
        }
        finally
        {
            if (Directory.Exists(tempPath)) Directory.Delete(tempPath, true);
        }
    }

    [Fact]
    public async Task Build_ShouldOrderByFrontMatter_WhenOrderByIsOrder()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), "MarkyOrderByTest_" + Guid.NewGuid());
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        File.WriteAllText(Path.Combine(inputDir, "c-last.md"), "---\norder: 3\n---\n# Last Page");
        File.WriteAllText(Path.Combine(inputDir, "a-first.md"), "---\norder: 1\n---\n# First Page");
        File.WriteAllText(Path.Combine(inputDir, "b-middle.md"), "---\norder: 2\n---\n# Middle Page");

        var builder = new SiteBuilder(
            inputDir, 
            outputDir, 
            null, 
            copyAssets: false, 
            preserveLineBreaks: false,
            autoGenerateHeaderIds: false,
            enablePrevNext: true,
            prevNextOrderBy: "order"
        );

        try
        {
            // Act
            builder.Build();

            // Assert - Middle page should have links to First and Last based on order field
            var middleContent = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "b-middle.html"));
            
            Assert.Contains("First Page", middleContent); // Previous
            Assert.Contains("Last Page", middleContent);  // Next
        }
        finally
        {
            if (Directory.Exists(tempPath)) Directory.Delete(tempPath, true);
        }
    }
}
