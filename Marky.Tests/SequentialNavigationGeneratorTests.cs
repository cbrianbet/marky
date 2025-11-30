using Xunit;

namespace Marky.Tests;

public class SequentialNavigationGeneratorTests
{
    private readonly string _testDir;

    public SequentialNavigationGeneratorTests()
    {
        _testDir = Path.Combine(Path.GetTempPath(), $"marky_seqnav_test_{Guid.NewGuid()}");
        Directory.CreateDirectory(_testDir);
    }

    [Fact]
    public void GenerateNavigation_SinglePage_ReturnsEmpty()
    {
        // Arrange
        CreateTestMarkdownFile("index.md", "# Home Page");
        var generator = new SequentialNavigationGenerator();

        // Act
        var result = generator.GenerateNavigation(_testDir, "index.md", 0);

        // Assert
        Assert.Empty(result);

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_TwoPages_GeneratesNextOnFirst()
    {
        // Arrange
        CreateTestMarkdownFile("page1.md", "# Page 1");
        CreateTestMarkdownFile("page2.md", "# Page 2");
        var generator = new SequentialNavigationGenerator();

        // Act
        var result = generator.GenerateNavigation(_testDir, "page1.md", 0);

        // Assert
        Assert.Contains("nav-next", result);
        Assert.Contains("Page 2", result);
        Assert.Contains("./page2.html", result);
        Assert.Contains("nav-previous nav-disabled", result); // Should have disabled previous

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_TwoPages_GeneratesPreviousOnLast()
    {
        // Arrange
        CreateTestMarkdownFile("page1.md", "# Page 1");
        CreateTestMarkdownFile("page2.md", "# Page 2");
        var generator = new SequentialNavigationGenerator();

        // Act
        var result = generator.GenerateNavigation(_testDir, "page2.md", 0);

        // Assert
        Assert.Contains("nav-previous", result);
        Assert.Contains("Page 1", result);
        Assert.Contains("./page1.html", result);
        Assert.Contains("nav-next nav-disabled", result); // Should have disabled next

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_ThreePages_MiddlePageHasBothLinks()
    {
        // Arrange
        CreateTestMarkdownFile("page1.md", "# Page 1");
        CreateTestMarkdownFile("page2.md", "# Page 2");
        CreateTestMarkdownFile("page3.md", "# Page 3");
        var generator = new SequentialNavigationGenerator();

        // Act
        var result = generator.GenerateNavigation(_testDir, "page2.md", 0);

        // Assert
        Assert.Contains("nav-previous", result);
        Assert.Contains("Page 1", result);
        Assert.Contains("nav-next", result);
        Assert.Contains("Page 3", result);

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_OrderedByPath_FollowsAlphabeticalOrder()
    {
        // Arrange
        CreateTestMarkdownFile("c-third.md", "# Third");
        CreateTestMarkdownFile("a-first.md", "# First");
        CreateTestMarkdownFile("b-second.md", "# Second");
        var generator = new SequentialNavigationGenerator(orderBy: "path");

        // Act
        var result = generator.GenerateNavigation(_testDir, "b-second.md", 0);

        // Assert
        Assert.Contains("First", result); // Previous should be First
        Assert.Contains("Third", result);  // Next should be Third

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_OrderedByTitle_FollowsTitleOrder()
    {
        // Arrange
        CreateTestMarkdownFile("file1.md", "# Zebra");
        CreateTestMarkdownFile("file2.md", "# Apple");
        CreateTestMarkdownFile("file3.md", "# Banana");
        var generator = new SequentialNavigationGenerator(orderBy: "title");

        // Act - Banana should be between Apple and Zebra
        var result = generator.GenerateNavigation(_testDir, "file3.md", 0);

        // Assert
        Assert.Contains("Apple", result);  // Previous
        Assert.Contains("Zebra", result);  // Next

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_OrderedByFrontMatter_FollowsOrderField()
    {
        // Arrange
        CreateTestMarkdownFile("page1.md", "---\norder: 3\n---\n# Page 1");
        CreateTestMarkdownFile("page2.md", "---\norder: 1\n---\n# Page 2");
        CreateTestMarkdownFile("page3.md", "---\norder: 2\n---\n# Page 3");
        var generator = new SequentialNavigationGenerator(orderBy: "order");

        // Act - Page 3 (order 2) should be between Page 2 (order 1) and Page 1 (order 3)
        var result = generator.GenerateNavigation(_testDir, "page3.md", 0);

        // Assert
        Assert.Contains("Page 2", result);  // Previous (order 1)
        Assert.Contains("Page 1", result);  // Next (order 3)

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_CustomLinkText_UsesProvidedText()
    {
        // Arrange
        CreateTestMarkdownFile("page1.md", "# Page 1");
        CreateTestMarkdownFile("page2.md", "# Page 2");
        var generator = new SequentialNavigationGenerator(
            previousText: "« Back",
            nextText: "Forward »"
        );

        // Act
        var result = generator.GenerateNavigation(_testDir, "page1.md", 0);

        // Assert
        Assert.Contains("Forward »", result);
        Assert.DoesNotContain("Next →", result);

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_NestedDirectory_CalculatesCorrectRelativePath()
    {
        // Arrange
        var subdir = Path.Combine(_testDir, "docs");
        Directory.CreateDirectory(subdir);
        CreateTestMarkdownFile("index.md", "# Home");
        CreateTestMarkdownFile(Path.Combine("docs", "page.md"), "# Doc Page");
        var generator = new SequentialNavigationGenerator();

        // Act - Page in subdirectory
        var result = generator.GenerateNavigation(_testDir, Path.Combine("docs", "page.md"), 1);

        // Assert
        Assert.Contains("../index.html", result); // Should use ../ for previous link

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_EscapesHtmlInTitles()
    {
        // Arrange
        CreateTestMarkdownFile("page1.md", "# Page with <script>alert('xss')</script>");
        CreateTestMarkdownFile("page2.md", "# Normal Page");
        var generator = new SequentialNavigationGenerator();

        // Act
        var result = generator.GenerateNavigation(_testDir, "page2.md", 0);

        // Assert
        Assert.Contains("&lt;script&gt;", result);
        Assert.DoesNotContain("<script>", result);

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_TitleFromFrontMatter_OverridesH1()
    {
        // Arrange
        CreateTestMarkdownFile("page1.md", "---\ntitle: Custom Title\n---\n# Original Title");
        CreateTestMarkdownFile("page2.md", "# Page 2");
        var generator = new SequentialNavigationGenerator();

        // Act
        var result = generator.GenerateNavigation(_testDir, "page2.md", 0);

        // Assert
        Assert.Contains("Custom Title", result);
        Assert.DoesNotContain("Original Title", result);

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GenerateNavigation_NoH1InFile_UsesFilename()
    {
        // Arrange
        CreateTestMarkdownFile("my-page.md", "Some content without a heading");
        CreateTestMarkdownFile("page2.md", "# Page 2");
        var generator = new SequentialNavigationGenerator();

        // Act
        var result = generator.GenerateNavigation(_testDir, "page2.md", 0);

        // Assert
        Assert.Contains("my-page", result);

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void GetDefaultCss_ReturnsValidCssString()
    {
        // Act
        var css = SequentialNavigationGenerator.GetDefaultCss();

        // Assert
        Assert.NotEmpty(css);
        Assert.Contains(".page-navigation", css);
        Assert.Contains(".nav-links", css);
        Assert.Contains(".nav-previous", css);
        Assert.Contains(".nav-next", css);
        Assert.Contains("@media", css); // Should include responsive styles
    }

    [Fact]
    public void GenerateNavigation_FirstAndLastPages_ShowDisabledPlaceholders()
    {
        // Arrange
        CreateTestMarkdownFile("page1.md", "# Page 1");
        CreateTestMarkdownFile("page2.md", "# Page 2");
        var generator = new SequentialNavigationGenerator();

        // Act
        var firstPageResult = generator.GenerateNavigation(_testDir, "page1.md", 0);
        var lastPageResult = generator.GenerateNavigation(_testDir, "page2.md", 0);

        // Assert - First page should have disabled previous
        Assert.Contains("nav-disabled", firstPageResult);
        
        // Assert - Last page should have disabled next
        Assert.Contains("nav-disabled", lastPageResult);

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void ClearCache_ForcesRescanOnNextGeneration()
    {
        // Arrange
        CreateTestMarkdownFile("page1.md", "# Page 1");
        CreateTestMarkdownFile("page2.md", "# Page 2");
        var generator = new SequentialNavigationGenerator();

        // First generation (builds cache)
        var result1 = generator.GenerateNavigation(_testDir, "page1.md", 0);
        Assert.Contains("Page 2", result1);

        // Add a new page
        CreateTestMarkdownFile("page0.md", "# Page 0");

        // Without clearing cache, should still see old order
        var result2 = generator.GenerateNavigation(_testDir, "page1.md", 0);
        
        // Clear cache and regenerate
        generator.ClearCache();
        var result3 = generator.GenerateNavigation(_testDir, "page1.md", 0);
        
        // Now should have both prev and next
        Assert.Contains("nav-previous", result3);
        Assert.Contains("Page 0", result3);

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    [Fact]
    public void PageInfo_InitializationTest()
    {
        // Arrange & Act
        var pageInfo = new PageInfo
        {
            FilePath = "/test/page.md",
            RelativePath = "page.md",
            HtmlPath = "page.html",
            Title = "Test Page",
            Order = 1
        };

        // Assert
        Assert.Equal("/test/page.md", pageInfo.FilePath);
        Assert.Equal("page.md", pageInfo.RelativePath);
        Assert.Equal("page.html", pageInfo.HtmlPath);
        Assert.Equal("Test Page", pageInfo.Title);
        Assert.Equal(1, pageInfo.Order);
        Assert.NotNull(pageInfo.Metadata);
    }

    [Fact]
    public void GenerateNavigation_MixedOrderValues_FallsBackToPath()
    {
        // Arrange - Some pages with order, some without
        CreateTestMarkdownFile("a-page.md", "---\norder: 100\n---\n# A Page");
        CreateTestMarkdownFile("b-page.md", "# B Page"); // No order
        CreateTestMarkdownFile("c-page.md", "---\norder: 50\n---\n# C Page");
        var generator = new SequentialNavigationGenerator(orderBy: "order");

        // Act - C Page (order 50) should come before A Page (order 100), both before B Page (no order)
        var result = generator.GenerateNavigation(_testDir, "a-page.md", 0);

        // Assert
        Assert.Contains("C Page", result); // Previous should be C Page (order 50)

        // Cleanup
        Directory.Delete(_testDir, true);
    }

    private void CreateTestMarkdownFile(string relativePath, string content)
    {
        var fullPath = Path.Combine(_testDir, relativePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (directory != null)
        {
            Directory.CreateDirectory(directory);
        }
        File.WriteAllText(fullPath, content);
    }
}

