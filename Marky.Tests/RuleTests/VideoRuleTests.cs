using Xunit;
using Marky.Rules;
using System.IO;
using Marky;

namespace Marky.Tests.RuleTests;

public class VideoRuleTests
{
    [Fact]
    public void Apply_WithYouTubeWatchUrl_GeneratesResponsiveIframeEmbed()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://youtube.com/watch?v=dQw4w9WgXcQ)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("video-container", result);
        Assert.Contains("youtube.com/embed/dQw4w9WgXcQ", result);
        Assert.Contains("<iframe", result);
        Assert.Contains("allowfullscreen", result);
        Assert.DoesNotContain("<img", result); // Should not generate img tag
    }

    [Fact]
    public void Apply_WithYouTubeShortUrl_GeneratesCorrectEmbed()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://youtu.be/dQw4w9WgXcQ)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("youtube.com/embed/dQw4w9WgXcQ", result);
        Assert.Contains("video-container", result);
    }

    [Fact]
    public void Apply_WithYouTubeUrlAndStartTime_IncludesStartTimeParameter()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://youtube.com/watch?v=dQw4w9WgXcQ&t=90s)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("youtube.com/embed/dQw4w9WgXcQ", result);
        Assert.Contains("start=90", result);
        Assert.Contains("video-container", result);
    }

    [Fact]
    public void Apply_WithVimeoUrl_GeneratesResponsiveIframeEmbed()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://vimeo.com/123456789)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("video-container", result);
        Assert.Contains("player.vimeo.com/video/123456789", result);
        Assert.Contains("<iframe", result);
        Assert.Contains("allowfullscreen", result);
        Assert.DoesNotContain("<img", result);
    }

    [Fact]
    public void Apply_WithVimeoUrlAndStartTime_IncludesStartTimeParameter()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://vimeo.com/123456789#t=2m30s)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("player.vimeo.com/video/123456789", result);
        Assert.Contains("#t=150", result); // 2m30s = 150 seconds
        Assert.Contains("video-container", result);
    }

    [Fact]
    public void Apply_WithLocalMp4File_GeneratesHtml5VideoTag()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](./local-video.mp4)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("video-container", result);
        Assert.Contains("<video", result);
        Assert.Contains("controls", result);
        Assert.Contains("local-video.mp4", result);
        Assert.Contains("<source", result);
        Assert.Contains("type=\"video/mp4\"", result);
        Assert.DoesNotContain("<img", result);
    }

    [Fact]
    public void Apply_WithLocalVideoFileAndCopyAssets_CopiesFileAndUpdatesPath()
    {
        // Arrange
        var inputDir = Path.Combine(Path.GetTempPath(), "marky-video-input");
        var outputDir = Path.Combine(Path.GetTempPath(), "marky-video-output");
        Directory.CreateDirectory(inputDir);
        Directory.CreateDirectory(outputDir);
        var sourceVideoPath = Path.Combine(inputDir, "test-video.mp4");
        File.WriteAllText(sourceVideoPath, "dummy video content");

        var rule = new VideoRule();
        rule.Configure(true, inputDir, outputDir);
        var markdown = "![video](./test-video.mp4)";
        var expectedCopiedVideoPath = Path.Combine(outputDir, "assets", "test-video.mp4");

        // Act
        var result = rule.Apply(markdown);

        // Assert
        Assert.Contains("assets/test-video.mp4", result);
        Assert.True(File.Exists(expectedCopiedVideoPath), "Video file should be copied to assets directory");
        Assert.Contains("video-container", result);
        Assert.Contains("<video", result);

        // Clean up
        Directory.Delete(inputDir, true);
        Directory.Delete(outputDir, true);
    }

    [Fact]
    public void Apply_WithNonVideoAltText_DoesNotProcessAsVideo()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![image](https://example.com/image.png)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        // Should return unchanged since alt text is not "video"
        Assert.Equal(markdown, result);
        Assert.DoesNotContain("video-container", result);
        Assert.DoesNotContain("<iframe", result);
        Assert.DoesNotContain("<video", result);
    }

    [Fact]
    public void Apply_WithVideoAltTextButNonVideoUrl_DoesNotProcess()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://example.com/image.png)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        // Should return unchanged since URL is not a recognized video URL
        Assert.Equal(markdown, result);
        Assert.DoesNotContain("video-container", result);
    }

    [Fact]
    public void Apply_WithYouTubeEmbedUrl_GeneratesCorrectEmbed()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://www.youtube.com/embed/dQw4w9WgXcQ)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("youtube.com/embed/dQw4w9WgXcQ", result);
        Assert.Contains("video-container", result);
    }

    [Fact]
    public void Apply_WithVimeoVideoUrl_GeneratesCorrectEmbed()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://vimeo.com/video/123456789)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("player.vimeo.com/video/123456789", result);
        Assert.Contains("video-container", result);
    }

    [Fact]
    public void Apply_WithLocalWebmFile_GeneratesCorrectMimeType()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](./video.webm)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("type=\"video/webm\"", result);
        Assert.Contains("video-container", result);
        Assert.Contains("<video", result);
    }

    [Fact]
    public void Apply_WithYouTubeTimeFormat_ConvertsTimeCorrectly()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://youtube.com/watch?v=dQw4w9WgXcQ&t=1m30s)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("start=90", result); // 1m30s = 90 seconds
        Assert.Contains("video-container", result);
    }

    [Fact]
    public void Apply_WithCustomAttributes_PreservesAttributes()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://youtube.com/watch?v=dQw4w9WgXcQ){class=\"custom-class\"}";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("class=\"custom-class\"", result);
        Assert.Contains("video-container", result);
    }

    [Fact]
    public void Apply_WithMultipleVideos_ProcessesAll()
    {
        // Arrange
        var rule = new VideoRule();
        var markdown = "![video](https://youtube.com/watch?v=abc123) and ![video](https://vimeo.com/456789)";
        
        // Act
        var result = rule.Apply(markdown);
        
        // Assert
        Assert.Contains("youtube.com/embed/abc123", result);
        Assert.Contains("player.vimeo.com/video/456789", result);
        var containerCount = (result.Length - result.Replace("video-container", "").Length) / "video-container".Length;
        Assert.Equal(2, containerCount); // Should have 2 video containers
    }
}

