using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Marky;
using Marky.Tests.TestHelpers;
using Xunit;

namespace Marky.Tests;

/// <summary>
/// End-to-end integration tests that verify CLI flags work through the entire pipeline:
/// CLI args → CliParser → Program → SiteBuilder → output files
/// </summary>
public class ProgramIntegrationTests
{
    [Fact]
    public async Task RunAsync_WithExternalLinksFlag_ShouldAddTargetBlankToExternalLinks()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "Visit [external site](https://example.com) and [internal](/page).";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        var args = new[] { inputFile, "--output", outputFile, "--external-links" };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await File.ReadAllTextAsync(outputFile);
            
            // External link should have target="_blank" and rel="noopener noreferrer"
            var externalLinkPattern = @"<a\s+href=""https://example\.com""[^>]*>external site</a>";
            var externalMatch = Regex.Match(html, externalLinkPattern, RegexOptions.IgnoreCase);
            Assert.True(externalMatch.Success, $"Expected external link with href='https://example.com'. Got: {html}");
            
            var externalTag = externalMatch.Value;
            Assert.True(Regex.IsMatch(externalTag, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
                $"Expected target=\"_blank\" in external link. Got: {externalTag}");
            Assert.True(Regex.IsMatch(externalTag, @"rel\s*=\s*""noopener\s+noreferrer""", RegexOptions.IgnoreCase),
                $"Expected rel=\"noopener noreferrer\" in external link. Got: {externalTag}");
            
            // Internal link should NOT have target="_blank"
            var internalLinkPattern = @"<a\s+href=""/page""[^>]*>internal</a>";
            var internalMatch = Regex.Match(html, internalLinkPattern, RegexOptions.IgnoreCase);
            Assert.True(internalMatch.Success, $"Expected internal link with href='/page'. Got: {html}");
            
            var internalTag = internalMatch.Value;
            Assert.False(Regex.IsMatch(internalTag, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
                $"Did not expect target=\"_blank\" in internal link. Got: {internalTag}");
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }

    [Fact]
    public async Task RunAsync_WithNoExternalLinksFlag_ShouldNotAddTargetBlankToExternalLinks()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "Visit [external site](https://example.com).";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        var args = new[] { inputFile, "--output", outputFile, "--no-external-links" };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await File.ReadAllTextAsync(outputFile);
            
            // External link should NOT have target="_blank"
            var linkPattern = @"<a\s+href=""https://example\.com""[^>]*>external site</a>";
            var match = Regex.Match(html, linkPattern, RegexOptions.IgnoreCase);
            Assert.True(match.Success, $"Expected link with href='https://example.com'. Got: {html}");
            
            var tag = match.Value;
            Assert.False(Regex.IsMatch(tag, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
                $"Did not expect target=\"_blank\" when --no-external-links is used. Got: {tag}");
            Assert.False(Regex.IsMatch(tag, @"rel\s*=\s*""noopener\s+noreferrer""", RegexOptions.IgnoreCase),
                $"Did not expect rel=\"noopener noreferrer\" when --no-external-links is used. Got: {tag}");
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }

    [Fact]
    public async Task RunAsync_WithoutExternalLinksFlag_ShouldDefaultToEnabled()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "Visit [external site](https://example.com).";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        // No --external-links or --no-external-links flag
        var args = new[] { inputFile, "--output", outputFile };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await File.ReadAllTextAsync(outputFile);
            
            // External link should have target="_blank" (default is enabled)
            var linkPattern = @"<a\s+href=""https://example\.com""[^>]*>external site</a>";
            var match = Regex.Match(html, linkPattern, RegexOptions.IgnoreCase);
            Assert.True(match.Success, $"Expected link with href='https://example.com'. Got: {html}");
            
            var tag = match.Value;
            Assert.True(Regex.IsMatch(tag, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase),
                $"Expected target=\"_blank\" by default. Got: {tag}");
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }

    [Fact]
    public async Task RunAsync_WithExternalLinksFlag_ShouldHandleMultipleExternalLinks()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "Visit [first](https://site1.com) and [second](https://site2.com).";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        var args = new[] { inputFile, "--output", outputFile, "--external-links" };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await File.ReadAllTextAsync(outputFile);
            
            // Both external links should have target="_blank"
            var firstLinkPattern = @"<a\s+href=""https://site1\.com""[^>]*>first</a>";
            var firstMatch = Regex.Match(html, firstLinkPattern, RegexOptions.IgnoreCase);
            Assert.True(firstMatch.Success);
            Assert.True(Regex.IsMatch(firstMatch.Value, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase));
            
            var secondLinkPattern = @"<a\s+href=""https://site2\.com""[^>]*>second</a>";
            var secondMatch = Regex.Match(html, secondLinkPattern, RegexOptions.IgnoreCase);
            Assert.True(secondMatch.Success);
            Assert.True(Regex.IsMatch(secondMatch.Value, @"target\s*=\s*""_blank""", RegexOptions.IgnoreCase));
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }

    [Fact]
    public async Task RunAsync_WithOrderByFlag_ShouldOrderPagesByFrontMatter()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), $"marky_e2e_test_{Guid.NewGuid()}");
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        
        // Create pages with order front matter
        File.WriteAllText(Path.Combine(inputDir, "c-page.md"), "---\norder: 3\n---\n# Third Page");
        File.WriteAllText(Path.Combine(inputDir, "a-page.md"), "---\norder: 1\n---\n# First Page");
        File.WriteAllText(Path.Combine(inputDir, "b-page.md"), "---\norder: 2\n---\n# Second Page");

        var args = new[] { inputDir, "--output", outputDir, "--order-by", "order" };
        var cts = new CancellationTokenSource();

        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);

            // Assert - Middle page (order 2) should have links to first and third
            var middleContent = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "b-page.html"));
            
            Assert.Contains("First Page", middleContent);  // Previous
            Assert.Contains("Third Page", middleContent);   // Next
            Assert.Contains("page-navigation", middleContent);
        }
        finally
        {
            if (Directory.Exists(tempPath))
            {
                Directory.Delete(tempPath, true);
            }
        }
    }

    [Fact]
    public async Task RunAsync_WithOrderByTitle_ShouldOrderPagesByTitle()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), $"marky_e2e_test_{Guid.NewGuid()}");
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        
        // Create pages - file names don't match title order
        File.WriteAllText(Path.Combine(inputDir, "file1.md"), "# Zebra Page");
        File.WriteAllText(Path.Combine(inputDir, "file2.md"), "# Apple Page");
        File.WriteAllText(Path.Combine(inputDir, "file3.md"), "# Banana Page");

        var args = new[] { inputDir, "--output", outputDir, "--order-by", "title" };
        var cts = new CancellationTokenSource();

        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);

            // Assert - Banana (middle alphabetically) should be between Apple and Zebra
            var bananaContent = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "file3.html"));
            
            Assert.Contains("Apple Page", bananaContent);  // Previous
            Assert.Contains("Zebra Page", bananaContent);   // Next
        }
        finally
        {
            if (Directory.Exists(tempPath))
            {
                Directory.Delete(tempPath, true);
            }
        }
    }

    [Fact]
    public async Task RunAsync_WithNoPrevNextFlag_ShouldNotIncludeNavigation()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), $"marky_e2e_test_{Guid.NewGuid()}");
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        
        File.WriteAllText(Path.Combine(inputDir, "page1.md"), "# Page 1");
        File.WriteAllText(Path.Combine(inputDir, "page2.md"), "# Page 2");

        var args = new[] { inputDir, "--output", outputDir, "--no-prev-next" };
        var cts = new CancellationTokenSource();

        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);

            // Assert - No prev/next navigation should be present
            var page1Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page1.html"));
            var page2Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page2.html"));
            
            Assert.DoesNotContain("page-navigation", page1Content);
            Assert.DoesNotContain("page-navigation", page2Content);
        }
        finally
        {
            if (Directory.Exists(tempPath))
            {
                Directory.Delete(tempPath, true);
            }
        }
    }

    [Fact]
    public async Task RunAsync_WithoutNoPrevNextFlag_ShouldIncludeNavigationByDefault()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), $"marky_e2e_test_{Guid.NewGuid()}");
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        
        File.WriteAllText(Path.Combine(inputDir, "page1.md"), "# Page 1");
        File.WriteAllText(Path.Combine(inputDir, "page2.md"), "# Page 2");

        var args = new[] { inputDir, "--output", outputDir };
        var cts = new CancellationTokenSource();

        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);

            // Assert - Prev/next navigation should be present by default
            var page1Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page1.html"));
            var page2Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page2.html"));
            
            Assert.Contains("page-navigation", page1Content);
            Assert.Contains("page-navigation", page2Content);
            Assert.Contains("Page 2", page1Content);  // Next link
            Assert.Contains("Page 1", page2Content);  // Previous link
        }
        finally
        {
            if (Directory.Exists(tempPath))
            {
                Directory.Delete(tempPath, true);
            }
        }
    }

    [Fact]
    public async Task RunAsync_WithOrderByPath_ShouldUseAlphabeticalFileOrder()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), $"marky_e2e_test_{Guid.NewGuid()}");
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        
        // Create files that will sort alphabetically by filename
        File.WriteAllText(Path.Combine(inputDir, "a-file.md"), "# Third Content");
        File.WriteAllText(Path.Combine(inputDir, "b-file.md"), "# First Content");
        File.WriteAllText(Path.Combine(inputDir, "c-file.md"), "# Second Content");

        var args = new[] { inputDir, "--output", outputDir, "--order-by", "path" };
        var cts = new CancellationTokenSource();

        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);

            // Assert - Middle file (b-file) should have a-file as prev, c-file as next
            var middleContent = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "b-file.html"));
            
            Assert.Contains("Third Content", middleContent);   // Previous (a-file)
            Assert.Contains("Second Content", middleContent);   // Next (c-file)
        }
        finally
        {
            if (Directory.Exists(tempPath))
            {
                Directory.Delete(tempPath, true);
            }
        }
    }

    [Fact]
    public async Task RunAsync_CombinedFlags_ShouldRespectMultipleOptions()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), $"marky_e2e_test_{Guid.NewGuid()}");
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        
        File.WriteAllText(Path.Combine(inputDir, "page1.md"), "---\norder: 2\n---\n# Page One");
        File.WriteAllText(Path.Combine(inputDir, "page2.md"), "---\norder: 1\n---\n# Page Two");
        File.WriteAllText(Path.Combine(inputDir, "page3.md"), "---\norder: 3\n---\n# Page Three");

        // Test with multiple flags including order-by
        var args = new[] { 
            inputDir, 
            "--output", outputDir, 
            "--order-by", "order",
            "--copy-assets",
            "--toc"
        };
        var cts = new CancellationTokenSource();

        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);

            // Assert - page1 (order 2) should be between page2 (order 1) and page3 (order 3)
            var page1Content = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page1.html"));
            
            Assert.Contains("Page Two", page1Content);    // Previous
            Assert.Contains("Page Three", page1Content);  // Next
            Assert.Contains("page-navigation", page1Content);
        }
        finally
        {
            if (Directory.Exists(tempPath))
            {
                Directory.Delete(tempPath, true);
            }
        }
    }

    [Fact]
    public async Task RunAsync_WithNumberHeadingsFlag_ShouldAddNumbersToHeadings()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "# Introduction\n\n## Background\n\n## Goals\n\n# Implementation";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        var args = new[] { inputFile, "--output", outputFile, "--number-headings" };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await FileTestHelper.ReadAllTextAsync(outputFile);
            
            // Check that headings have number spans
            Assert.Contains("heading-number", html);
            Assert.Contains("1. ", html);      // First h1
            Assert.Contains("1.1. ", html);    // First h2
            Assert.Contains("1.2. ", html);    // Second h2
            Assert.Contains("2. ", html);      // Second h1
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }

    [Fact]
    public async Task RunAsync_WithoutNumberHeadingsFlag_ShouldNotAddNumbers()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "# Introduction\n\n## Background";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        var args = new[] { inputFile, "--output", outputFile };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await FileTestHelper.ReadAllTextAsync(outputFile);
            
            // No heading-number spans should be present
            Assert.DoesNotContain("heading-number", html);
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }

    [Fact]
    public async Task RunAsync_WithHeadingStartLevel_ShouldSkipLowerLevels()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "# Title\n\n## Section One\n\n### Subsection\n\n## Section Two";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        var args = new[] { inputFile, "--output", outputFile, "--number-headings", "--heading-start-level", "2" };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await FileTestHelper.ReadAllTextAsync(outputFile);
            
            // h1 should NOT have a number (it's below start level 2)
            // Check that h1 doesn't have a heading-number span before it
            var h1Pattern = @"<h1[^>]*>(<span class=""heading-number"">.*?</span>)?Title";
            var h1Match = Regex.Match(html, h1Pattern);
            Assert.True(h1Match.Success);
            Assert.False(h1Match.Groups[1].Success || !string.IsNullOrEmpty(h1Match.Groups[1].Value), 
                "h1 should not have heading-number span when start level is 2");
            
            // h2 should start numbering at 1
            Assert.Contains(">1. </span>Section One", html);
            Assert.Contains(">2. </span>Section Two", html);
            
            // h3 should be 1.1
            Assert.Contains(">1.1. </span>Subsection", html);
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }

    [Fact]
    public async Task RunAsync_WithHeadingDepth_ShouldLimitNesting()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "# One\n\n## Two\n\n### Three\n\n#### Four";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        var args = new[] { inputFile, "--output", outputFile, "--number-headings", "--heading-depth", "2" };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await FileTestHelper.ReadAllTextAsync(outputFile);
            
            // With depth 2, numbers should be limited to x.x format
            Assert.Contains(">1. </span>One", html);       // h1 = 1
            Assert.Contains(">1.1. </span>Two", html);     // h2 = 1.1
            Assert.Contains(">1.1. </span>Three", html);   // h3 = 1.1 (depth limited)
            Assert.Contains(">1.1. </span>Four", html);    // h4 = 1.1 (depth limited)
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }

    [Fact]
    public async Task RunAsync_WithHeadingFormat_ShouldUseCustomFormat()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "# First Section\n\n## Subsection";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        var args = new[] { inputFile, "--output", outputFile, "--number-headings", "--heading-format", "Section {0} - " };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await FileTestHelper.ReadAllTextAsync(outputFile);
            
            Assert.Contains("Section 1 - ", html);
            Assert.Contains("Section 1.1 - ", html);
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }

    [Fact]
    public async Task RunAsync_WithNumberHeadingsInSiteMode_ShouldNumberAllPages()
    {
        // Arrange
        var tempPath = Path.Combine(Path.GetTempPath(), $"marky_e2e_test_{Guid.NewGuid()}");
        var inputDir = Path.Combine(tempPath, "input");
        var outputDir = Path.Combine(tempPath, "output");
        
        Directory.CreateDirectory(inputDir);
        
        File.WriteAllText(Path.Combine(inputDir, "page1.md"), "# Introduction\n\n## Background");
        File.WriteAllText(Path.Combine(inputDir, "page2.md"), "# Methods\n\n## Approach\n\n## Results");

        var args = new[] { inputDir, "--output", outputDir, "--number-headings" };
        var cts = new CancellationTokenSource();

        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);

            // Assert - Each page should have its own numbering reset
            var page1Html = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page1.html"));
            var page2Html = await FileTestHelper.ReadAllTextAsync(Path.Combine(outputDir, "page2.html"));
            
            // Page 1 should have 1. Introduction, 1.1 Background
            Assert.Contains("heading-number", page1Html);
            Assert.Contains(">1. </span>Introduction", page1Html);
            Assert.Contains(">1.1. </span>Background", page1Html);
            
            // Page 2 should restart numbering: 1. Methods, 1.1 Approach, 1.2 Results
            Assert.Contains("heading-number", page2Html);
            Assert.Contains(">1. </span>Methods", page2Html);
            Assert.Contains(">1.1. </span>Approach", page2Html);
            Assert.Contains(">1.2. </span>Results", page2Html);
        }
        finally
        {
            if (Directory.Exists(tempPath))
            {
                Directory.Delete(tempPath, true);
            }
        }
    }

    [Fact]
    public async Task RunAsync_NumberHeadingsWithToc_ShouldWorkTogether()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var markdown = "[TOC]\n\n# Introduction\n\n## Background\n\n# Conclusion";
        
        await File.WriteAllTextAsync(inputFile, markdown);
        
        var args = new[] { inputFile, "--output", outputFile, "--number-headings", "--toc" };
        var cts = new CancellationTokenSource();
        
        try
        {
            // Act
            await Program.RunAsync(args, cts.Token);
            
            // Assert
            var html = await FileTestHelper.ReadAllTextAsync(outputFile);
            
            // Both TOC and numbered headings should be present
            Assert.Contains("<ul>", html);  // TOC
            Assert.Contains("heading-number", html);  // Numbered headings
            Assert.Contains(">1. </span>Introduction", html);
            Assert.Contains(">2. </span>Conclusion", html);
        }
        finally
        {
            if (File.Exists(inputFile)) File.Delete(inputFile);
            if (File.Exists(outputFile)) File.Delete(outputFile);
        }
    }
}