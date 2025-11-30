using Xunit;
using System.IO;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Marky.Tests;

public class BreadcrumbGeneratorTests : IDisposable
{
    private readonly string _tempDir;

    public BreadcrumbGeneratorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"marky_breadcrumb_test_{Guid.NewGuid()}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, true);
        }
    }

    [Fact]
    public void GenerateBreadcrumb_RootFile_ReturnsHomeOnly()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = "index.md";

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("Home", result);
        Assert.Contains("breadcrumb", result);
    }

    [Fact]
    public void GenerateBreadcrumb_NestedFile_ReturnsFullPath()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "guide", "introduction.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("Home", result);
        Assert.Contains("Docs", result);
        Assert.Contains("Guide", result);
        // Current page should not be included by default
        Assert.DoesNotContain("Introduction", result);
    }

    [Fact]
    public void GenerateBreadcrumb_WithCustomHomeLabel_UsesCustomLabel()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "guide.md");
        var metadata = new Dictionary<string, object>
        {
            { "breadcrumb_home", "Root" }
        };

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath, metadata);

        // Assert
        Assert.Contains("Root", result);
        Assert.DoesNotContain("Home", result);
    }

    [Fact]
    public void GenerateBreadcrumb_WithCustomBreadcrumbLabel_UsesCustomLabel()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "getting-started.md");
        var metadata = new Dictionary<string, object>
        {
            { "breadcrumb_label", "Quick Start" },
            { "breadcrumb_include_current", true }
        };

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath, metadata);

        // Assert
        Assert.Contains("Quick Start", result);
        Assert.DoesNotContain("Getting Started", result); // Should use custom label instead
    }

    [Fact]
    public void GenerateBreadcrumb_WithIncludeCurrentPage_IncludesCurrentPage()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "introduction.md");
        var metadata = new Dictionary<string, object>
        {
            { "breadcrumb_include_current", true },
            { "title", "Getting Started" }
        };

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath, metadata);

        // Assert
        Assert.Contains("Getting Started", result);
    }

    [Fact]
    public void GenerateBreadcrumb_WithCustomSeparator_UsesCustomSeparator()
    {
        // Arrange
        var generator = new BreadcrumbGenerator(" > ");
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "guide.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains(" &gt; ", result); // HTML encoded >
    }

    [Fact]
    public void GenerateBreadcrumb_WithSchemaOrg_IncludesSchemaMarkup()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "guide.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath, includeSchemaOrg: true);

        // Assert
        Assert.Contains("https://schema.org/BreadcrumbList", result);
        Assert.Contains("itemscope", result);
        Assert.Contains("itemprop=\"itemListElement\"", result);
        Assert.Contains("itemprop=\"position\"", result);
    }

    [Fact]
    public void GenerateBreadcrumb_WithoutSchemaOrg_DoesNotIncludeSchemaMarkup()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "guide.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath, includeSchemaOrg: false);

        // Assert
        Assert.DoesNotContain("schema.org", result);
        Assert.DoesNotContain("itemscope", result);
        Assert.DoesNotContain("itemprop", result);
    }

    [Fact]
    public void GenerateBreadcrumb_EmptyPath_ReturnsEmptyString()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = "";

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void GenerateBreadcrumb_WithKebabCase_ConvertsToTitleCase()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("user-guide", "getting-started.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("User Guide", result);
    }

    [Fact]
    public void GenerateBreadcrumb_WithSnakeCase_ConvertsToTitleCase()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("api_documentation", "quick_start.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("Api Documentation", result);
    }

    [Fact]
    public void GenerateBreadcrumb_WithDirectoryIndexFile_ReadsCustomLabel()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        
        // Create a directory with an index.md file
        var docsDir = Path.Combine(rootDir, "docs");
        Directory.CreateDirectory(docsDir);
        
        var indexContent = @"---
title: Documentation Portal
---
# Welcome";
        File.WriteAllText(Path.Combine(docsDir, "index.md"), indexContent);

        var filePath = Path.Combine("docs", "guide.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("Documentation Portal", result);
    }

    [Fact]
    public void GenerateBreadcrumb_WithDirectoryBreadcrumbLabel_PrefersCustomLabel()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        
        // Create a directory with an index.md file that has breadcrumb_label
        var docsDir = Path.Combine(rootDir, "docs");
        Directory.CreateDirectory(docsDir);
        
        var indexContent = @"---
title: Documentation Portal
breadcrumb_label: Docs
---
# Welcome";
        File.WriteAllText(Path.Combine(docsDir, "index.md"), indexContent);

        var filePath = Path.Combine("docs", "guide.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("Docs", result);
        Assert.DoesNotContain("Documentation Portal", result);
    }

    [Fact]
    public void GenerateBreadcrumb_GeneratesValidHtml()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "guide", "introduction.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("<nav", result);
        Assert.Contains("aria-label=\"Breadcrumb\"", result);
        Assert.Contains("<ol", result); // Just check for opening, attributes may vary
        Assert.Contains("</ol>", result);
        Assert.Contains("</nav>", result);
        Assert.Contains("<li", result); // Just check for opening, attributes may vary
        Assert.Contains("</li>", result);
    }

    [Fact]
    public void GenerateBreadcrumb_LinksAreRelative()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "guide", "introduction.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        // Home should link relatively from nested file
        Assert.Contains("../../index.html", result);
    }

    [Fact]
    public void GenerateBreadcrumb_DeepNestedPath_GeneratesCorrectStructure()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("a", "b", "c", "d", "file.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("Home", result);
        Assert.Contains(">A<", result);
        Assert.Contains(">B<", result);
        Assert.Contains(">C<", result);
        Assert.Contains(">D<", result);
    }

    [Fact]
    public void GenerateBreadcrumb_HtmlEncodesLabels()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = "test.md";
        var metadata = new Dictionary<string, object>
        {
            { "breadcrumb_home", "<script>alert('xss')</script>" },
            { "breadcrumb_include_current", true },
            { "breadcrumb_label", "Test & Demo" }
        };

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath, metadata);

        // Assert
        Assert.DoesNotContain("<script>", result);
        Assert.Contains("&amp;", result);
        Assert.Contains("&lt;", result);
        Assert.Contains("&gt;", result);
    }

    [Fact]
    public void GenerateBreadcrumb_AriaLabel_IsPresent()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "guide.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("aria-label=\"Breadcrumb\"", result);
    }

    [Fact]
    public void GenerateBreadcrumb_SeparatorHasAriaHidden()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        var filePath = Path.Combine("docs", "guide.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("aria-hidden=\"true\"", result);
    }

    [Fact]
    public void GenerateBreadcrumb_WithDirectoryH1Title_UsesH1AsLabel()
    {
        // Arrange
        var generator = new BreadcrumbGenerator();
        var rootDir = _tempDir;
        
        // Create a directory with an index.md file that has H1 but no front matter
        var docsDir = Path.Combine(rootDir, "docs");
        Directory.CreateDirectory(docsDir);
        
        var indexContent = "# Documentation Hub\n\nWelcome to the docs!";
        File.WriteAllText(Path.Combine(docsDir, "index.md"), indexContent);

        var filePath = Path.Combine("docs", "guide.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("Documentation Hub", result);
    }

    [Fact]
    public void GenerateBreadcrumb_MultipleNestedWithCustomLabels_WorksCorrectly()
    {
        // Arrange
        var generator = new BreadcrumbGenerator(" → ");
        var rootDir = _tempDir;
        
        // Create nested directories with index files
        var docsDir = Path.Combine(rootDir, "docs");
        Directory.CreateDirectory(docsDir);
        File.WriteAllText(Path.Combine(docsDir, "index.md"), "---\ntitle: Documentation\n---");
        
        var apiDir = Path.Combine(docsDir, "api");
        Directory.CreateDirectory(apiDir);
        File.WriteAllText(Path.Combine(apiDir, "index.md"), "---\nbreadcrumb_label: API Reference\n---");

        var filePath = Path.Combine("docs", "api", "endpoints.md");

        // Act
        var result = generator.GenerateBreadcrumb(rootDir, filePath);

        // Assert
        Assert.Contains("Home", result);
        Assert.Contains("Documentation", result);
        Assert.Contains("API Reference", result);
        Assert.Contains("→", result);
    }
}

