using Marky.Utils;

namespace Marky.Tests;

public class ReadingTimeTests : IDisposable
{
    private readonly string _tempThemeDir;
    private readonly string _templateFile;

    public ReadingTimeTests()
    {
        // Create a temporary theme directory with a minimal template that uses {{body}}
        _tempThemeDir = Path.Combine(Path.GetTempPath(), "marky_test_theme_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempThemeDir);
        _templateFile = Path.Combine(_tempThemeDir, "template.html");

        // Minimal template containing head, body and {{body}} placeholder
        var template = @"
<!doctype html>
<html>
<head>
<meta charset=""utf-8"">
<title>{{title}}</title>
{{head_extra}}
</head>
<body>
{{body}}
{{body_end}}
</body>
</html>";
        File.WriteAllText(_templateFile, template);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempThemeDir))
                Directory.Delete(_tempThemeDir, true);
        }
        catch
        {
            // ignore cleanup errors
        }
    }

    [Fact]
    public void WordCounter_CountsWordsCorrectly_SimpleSentence()
    {
        var text = "Hello, world! This is a test.";
        var count = WordCounter.CountWords(text);
        Assert.Equal(6, count);
    }

    [Fact]
    public void WordCounter_HandlesEmptyString()
    {
        Assert.Equal(0, WordCounter.CountWords(string.Empty));
        Assert.Equal(0, WordCounter.CountWords(null!));
        Assert.Equal(0, WordCounter.CountWords("   \n\t  "));
    }

    [Fact]
    public void ReadingTimeEstimator_RoundsUpCorrectly()
    {
        var reading = ReadingTimeEstimator.Estimate(450, 200); // 450/200 = 2.25 -> 3
        Assert.Equal(3, reading.Minutes);
        Assert.Equal("3 min read", reading.Text);
        Assert.Equal(450, reading.WordCount);

        var reading2 = ReadingTimeEstimator.Estimate(1, 200);
        Assert.Equal(1, reading2.Minutes);
        Assert.Equal("1 min read", reading2.Text);
    }

    [Fact]
    public void Converter_AddsReadingTimeMetadata_WhenEnabled()
    {
        var converter = new MarkdownConverter
        {
            EnableReadingTime = true,
            WordsPerMinute = 200
        };

        var markdown = string.Join('\n', new[]
        {
            "This is a short post with a handful of words.",
            "Another line here."
        });

        var html = converter.Convert(markdown, generateToc: false);

        Assert.True(converter.Metadata.ContainsKey("word_count"));
        Assert.True(converter.Metadata.ContainsKey("reading_time_minutes"));
        Assert.True(converter.Metadata.ContainsKey("reading_time_text"));

        var wordCount = Convert.ToInt32(converter.Metadata["word_count"]);
        var minutes = Convert.ToInt32(converter.Metadata["reading_time_minutes"]);
        var text = converter.Metadata["reading_time_text"]?.ToString() ?? string.Empty;

        Assert.True(wordCount > 0, "Word count should be > 0");
        Assert.True(minutes >= 1, "Minutes should be at least 1 for non-empty content");
        Assert.Contains("min read", text);
    }

    [Fact]
    public void Converter_DoesNotAddReadingTimeMetadata_WhenDisabled()
    {
        var converter = new MarkdownConverter
        {
            EnableReadingTime = false
        };

        var markdown = "This is some content that would otherwise be counted.";
        var html = converter.Convert(markdown, generateToc: false);

        Assert.False(converter.Metadata.ContainsKey("word_count"));
        Assert.False(converter.Metadata.ContainsKey("reading_time_minutes"));
        Assert.False(converter.Metadata.ContainsKey("reading_time_text"));
    }

    [Fact]
    public void Converter_UsesWpmOverride_WhenSet()
    {
        var converter = new MarkdownConverter
        {
            EnableReadingTime = true,
            WordsPerMinute = 100 // slow reader -> larger minutes
        };

        var markdown = string.Join(' ', new string[250].Select((_, i) => "word")); // 250 words
        var html = converter.Convert(markdown, generateToc: false);

        Assert.True(converter.Metadata.ContainsKey("reading_time_minutes"));
        var minutes = Convert.ToInt32(converter.Metadata["reading_time_minutes"]);
        // 250/100 -> 2.5 -> 3
        Assert.Equal(3, minutes);
    }

    [Fact]
    public void HtmlBuilder_IncludesReadingTimeText_WhenMetadataPresent()
    {
        // Build a fake theme info structure (Theme) with the template file name set to our temp template
        var theme = new Theme { Template = Path.GetFileName(_templateFile), Stylesheet = "" };
        var htmlBuilder = new HtmlBuilder();

        var metadata = new Dictionary<string, object>
        {
            ["title"] = "Test Document",
            ["reading_time_text"] = "2 min read",
            ["word_count"] = 400
        };

        // Put some body content that we can look for in the output
        htmlBuilder.AppendBody("<main><article><p>Hello world</p></article></main>");
        var html = htmlBuilder.ToString(metadata, theme, _tempThemeDir);

        // The final HTML must contain the human readable reading time and the word count somewhere
        Assert.Contains("2 min read", html);
        Assert.Contains("400", html);
        // Also ensure the body content is present
        Assert.Contains("<main><article><p>Hello world</p></article></main>", html);
    }

    [Fact]
    public void HtmlBuilder_DoesNotInjectReadingTimeText_WhenMetadataMissing()
    {
        var theme = new Theme { Template = Path.GetFileName(_templateFile), Stylesheet = "" };
        var htmlBuilder = new HtmlBuilder();

        var metadata = new Dictionary<string, object>
        {
            ["title"] = "Test Document"
            // no reading time keys
        };

        htmlBuilder.AppendBody("<main><article><p>Content</p></article></main>");
        var html = htmlBuilder.ToString(metadata, theme, _tempThemeDir);

        // Should not contain literal placeholders (templates should not be required to include them)
        Assert.DoesNotContain("{{reading_time_text}}", html);
        Assert.DoesNotContain("{{word_count}}", html);

        // And should not contain a rogue "min read" from missing metadata
        Assert.DoesNotContain("min read", html);
    }
}
