using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Marky;
using System;

namespace Marky.Tests;

public class ThemeTests
{
    private readonly string _testThemeDir;
    private readonly string _tempInputFile;
    private readonly string _tempOutputFile;

    public ThemeTests()
    {
        _testThemeDir = Path.Combine(Path.GetTempPath(), "MarkyTestTheme" + Path.GetRandomFileName());
        Directory.CreateDirectory(_testThemeDir);

        // Create a dummy theme.json
        File.WriteAllText(Path.Combine(_testThemeDir, "theme.json"), 
            "{\"name\": \"Test Theme\", \"stylesheet\": \"custom.css\", \"template\": \"custom.html\"}");

        // Create a dummy custom.css
        File.WriteAllText(Path.Combine(_testThemeDir, "custom.css"), "body { color: red; }");

        // Create a dummy custom.html template
        File.WriteAllText(Path.Combine(_testThemeDir, "custom.html"), 
            "<!DOCTYPE html><html><head><title>{{title}}</title>{{head_extra}}<link rel=\"stylesheet\" href=\"{{stylesheet_path}}\"></head><body>{{body}}</body></html>");

        _tempInputFile = Path.Combine(Path.GetTempPath(), "test_input.md");
        _tempOutputFile = Path.Combine(Path.GetTempPath(), "test_output.html");
    }

    private void Dispose()
    {
        if (Directory.Exists(_testThemeDir))
        {
            Directory.Delete(_testThemeDir, true);
        }
        if (File.Exists(_tempInputFile))
        {
            File.Delete(_tempInputFile);
        }
        if (File.Exists(_tempOutputFile))
        {
            File.Delete(_tempOutputFile);
        }
    }

    [Fact]
    public void Debug_ThemePath()
    {
        var baseDir = AppContext.BaseDirectory;
        var expectedThemePath = Path.Combine(baseDir, "Themes", "default");
        Console.WriteLine($"App Base Directory: {baseDir}");
        Console.WriteLine($"Expected Theme Path: {expectedThemePath}");
        Assert.True(Directory.Exists(expectedThemePath), $"Expected theme directory not found: {expectedThemePath}");
    }

    [Fact]
    public void ThemeManager_LoadsDefaultTheme_WhenNoPathSpecified()
    {
        var themeManager = new ThemeManager();
        var loadedThemeInfo = themeManager.LoadTheme();

        Assert.NotNull(loadedThemeInfo);
        Assert.Equal("Default Theme", loadedThemeInfo.Theme.Name);
        Assert.True(Directory.Exists(loadedThemeInfo.ThemeDirectoryPath));
    }

    [Fact]
    public void ThemeManager_LoadsCustomTheme_WhenPathSpecified()
    {
        var themeManager = new ThemeManager();
        var loadedThemeInfo = themeManager.LoadTheme(_testThemeDir);

        Assert.NotNull(loadedThemeInfo);
        Assert.Equal("Test Theme", loadedThemeInfo.Theme.Name);
        Assert.Equal(_testThemeDir, loadedThemeInfo.ThemeDirectoryPath);
        Assert.Equal("custom.css", loadedThemeInfo.Theme.Stylesheet);
        Assert.Equal("custom.html", loadedThemeInfo.Theme.Template);
    }

    [Fact]
    public void HtmlBuilder_UsesCustomThemeTemplateAndStylesheet()
    {
        var metadata = new Dictionary<string, object>
        {
            { "title", "My Custom Doc" },
            { "author", "Test Author" }
        };
        var theme = new Theme { Name = "Test Theme", Stylesheet = "custom.css", Template = "custom.html" };
        var htmlBuilder = new HtmlBuilder();
        htmlBuilder.AppendBody("<h1>Hello</h1>");

        var html = htmlBuilder.ToString(metadata, theme, _testThemeDir);

        Assert.Contains("<title>My Custom Doc</title>", html);
        Assert.Contains("<meta name=\"author\" content=\"Test Author\">", html);
        Assert.Contains("<link rel=\"stylesheet\" href=\"custom.css\">", html);
        Assert.Contains("<h1>Hello</h1>", html);
        Assert.DoesNotContain("<style>", html); // Should not contain default style if custom stylesheet is used
    }

    [Fact]
    public void HtmlBuilder_UsesDefaultStyles_IfNoCustomStylesheet()
    {
        var metadata = new Dictionary<string, object>
        {
            { "title", "No Style Doc" }
        };
        var theme = new Theme { Name = "No Style Theme", Stylesheet = "", Template = "custom.html" }; // Empty stylesheet
        var htmlBuilder = new HtmlBuilder();
        htmlBuilder.AppendBody("<p>Content</p>");

        var html = htmlBuilder.ToString(metadata, theme, _testThemeDir);

        Assert.Contains("<title>No Style Doc</title>", html);
        Assert.Contains("<style>", html); // Should contain default style
        Assert.Contains("body { font-family: sans-serif;", html);
    }
}
