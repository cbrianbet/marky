using Marky;
using Xunit;
using System.IO;
using System.Collections.Generic;

namespace Marky.Tests.RuleTests;

public class FrontMatterTests
{
    private readonly MarkdownConverter _converter = new();

    [Fact]
    public void Convert_WithValidFrontMatter_ParsesMetadata()
    {
        var markdown = @"---
title: My Test Document
author: John Doe
---
# Header

This is some text.";

        _converter.EnableReadingTime = false;
        _converter.Convert(markdown);

        Assert.Equal(2, _converter.Metadata.Count);
        Assert.Equal("My Test Document", _converter.Metadata["title"]);
        Assert.Equal("John Doe", _converter.Metadata["author"]);
    }

    [Fact]
    public void Convert_WithValidFrontMatter_RemovesFrontMatterFromHtml()
    {
        var markdown = @"---
title: My Test Document
author: John Doe
---
# Header

This is some text.";

        var html = _converter.Convert(markdown);

        Assert.DoesNotContain("---", html);
        Assert.DoesNotContain("title: My Test Document", html);
        Assert.DoesNotContain("author: John Doe", html);
        Assert.Contains("<h1 id=\"header\">Header</h1>", html);
    }

    [Fact]
    public void Convert_WithoutFrontMatter_HasEmptyMetadata()
    {
        var markdown = @"# Header

This is some text.";

        _converter.EnableReadingTime = false;
        _converter.Convert(markdown);

        Assert.Empty(_converter.Metadata);
    }

    [Fact]
    public void Convert_WithInvalidFrontMatter_TreatsAsContent()
    {
        var markdown = @"---
this is not valid yaml
---
# Header";

        _converter.EnableReadingTime = false;
        var html = _converter.Convert(markdown);

        Assert.Empty(_converter.Metadata);
        Assert.Contains("<hr />", html); // The first --- should be a horizontal rule
        Assert.DoesNotContain("<p>this is not valid yaml</p>", html);
        Assert.Contains("<h2 id=\"this-is-not-valid-yaml\">this is not valid yaml</h2>", html); // The text and second --- should be an H2
        Assert.Contains("<h1 id=\"header\">Header</h1>", html);
    }

    [Fact]
    public void HtmlBuilder_UsesMetadataForTitleAndMetaTags()
    {
        var builder = new HtmlBuilder();
        var metadata = new Dictionary<string, object>
        {
            { "title", "Custom Title" },
            { "author", "Jane Smith" },
            { "keywords", "test, markdown" }
        };

        var themeManager = new ThemeManager();
        var loadedThemeInfo = themeManager.LoadTheme(); // Load default theme

        var html = builder.ToString(metadata, loadedThemeInfo.Theme, loadedThemeInfo.ThemeDirectoryPath);

        Assert.Contains("<title>Custom Title</title>", html);
        Assert.Contains("<meta name=\"author\" content=\"Jane Smith\">", html);
        Assert.Contains("<meta name=\"keywords\" content=\"test, markdown\">", html);
    }
}
