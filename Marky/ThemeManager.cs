using System;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace Marky;

public class ThemeManager
{
    private readonly string _defaultThemePath;

    public ThemeManager()
    {
        _defaultThemePath = Path.Combine(AppContext.BaseDirectory, "Themes", "default");
    }

    public LoadedThemeInfo LoadTheme(string? themePath = null)
    {
        var pathToLoad = themePath ?? _defaultThemePath;

        if (!Directory.Exists(pathToLoad))
        {
            throw new DirectoryNotFoundException($"Theme directory not found: {pathToLoad}");
        }

        var themeJsonPath = Path.Combine(pathToLoad, "theme.json");
        if (!File.Exists(themeJsonPath))
        {
            throw new FileNotFoundException($"theme.json not found in theme directory: {pathToLoad}");
        }

        try
        {
            var jsonContent = File.ReadAllText(themeJsonPath);
            var theme = JsonSerializer.Deserialize<Theme>(jsonContent);
            return new LoadedThemeInfo
            {
                Theme = theme ?? throw new InvalidDataException("Failed to deserialize theme.json."),
                ThemeDirectoryPath = pathToLoad
            };
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"Error parsing theme.json: {ex.Message}");
        }
        catch (Exception ex)
        {
            throw new IOException($"An error occurred while reading the theme file: {ex.Message}");
        }
    }
}
