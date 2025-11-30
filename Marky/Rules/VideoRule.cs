using System.IO;
using System.Text.RegularExpressions;
using Marky.Utils;

namespace Marky.Rules;

/// <summary>
/// A rule to convert Markdown video syntax (![video](url)) into HTML video embeds.
/// Supports YouTube, Vimeo, and local video files with responsive wrappers.
/// </summary>
public class VideoRule : IParseRule
{
    private static readonly Regex VideoRegex = new(@"!\[(.*?)\]\((.*?)\)(?:\{(.*?)\})?", RegexOptions.Compiled);
    
    // YouTube URL patterns
    private static readonly Regex YouTubeWatchRegex = new(@"youtube\.com/watch\?v=([a-zA-Z0-9_-]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex YouTubeShortRegex = new(@"youtu\.be/([a-zA-Z0-9_-]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex YouTubeEmbedRegex = new(@"youtube\.com/embed/([a-zA-Z0-9_-]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    
    // Vimeo URL patterns
    private static readonly Regex VimeoRegex = new(@"vimeo\.com/(?:video/)?(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    
    // Video file extensions
    private static readonly string[] VideoExtensions = { ".mp4", ".webm", ".ogg", ".ogv", ".mov", ".avi", ".mkv" };

    private bool _copyAssets;
    private string? _inputDirectory;
    private string? _outputDirectory;

    public void Configure(bool copyAssets, string inputDirectory, string outputDirectory)
    {
        _copyAssets = copyAssets;
        _inputDirectory = inputDirectory;
        _outputDirectory = outputDirectory;
    }

    /// <inheritdoc/>
    public string Apply(string markdown)
    {
        return VideoRegex.Replace(markdown, match =>
        {
            string alt = match.Groups[1].Value;
            string src = match.Groups[2].Value;
            string attributes = match.Groups.Count > 3 ? match.Groups[3].Value : string.Empty;

            // Only process if alt text is "video" (case-insensitive)
            if (!string.Equals(alt, "video", StringComparison.OrdinalIgnoreCase))
            {
                return match.Value; // Return unchanged if not a video
            }

            // Check for YouTube URLs
            var youtubeVideoId = ExtractYouTubeVideoId(src);
            if (youtubeVideoId != null)
            {
                return GenerateYouTubeEmbed(youtubeVideoId, src, attributes);
            }

            // Check for Vimeo URLs
            var vimeoVideoId = ExtractVimeoVideoId(src);
            if (vimeoVideoId != null)
            {
                return GenerateVimeoEmbed(vimeoVideoId, src, attributes);
            }

            // Check for local video files
            if (IsLocalVideoFile(src))
            {
                return GenerateLocalVideoEmbed(src, attributes);
            }

            // If it's a video syntax but not recognized, return unchanged
            return match.Value;
        });
    }

    private string? ExtractYouTubeVideoId(string url)
    {
        // Try youtube.com/watch?v= format
        var match = YouTubeWatchRegex.Match(url);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }

        // Try youtu.be/ format
        match = YouTubeShortRegex.Match(url);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }

        // Try youtube.com/embed/ format
        match = YouTubeEmbedRegex.Match(url);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }

        return null;
    }

    private string? ExtractVimeoVideoId(string url)
    {
        var match = VimeoRegex.Match(url);
        if (match.Success)
        {
            return match.Groups[1].Value;
        }
        return null;
    }

    private bool IsLocalVideoFile(string path)
    {
        if (string.IsNullOrEmpty(path))
            return false;

        var extension = Path.GetExtension(path).ToLowerInvariant();
        return VideoExtensions.Contains(extension);
    }

    private string GenerateYouTubeEmbed(string videoId, string originalUrl, string attributes)
    {
        // Extract start time from URL (t= parameter)
        var startTime = ExtractStartTime(originalUrl, "t=");
        
        // Build embed URL
        var embedUrl = $"https://www.youtube.com/embed/{videoId}";
        if (!string.IsNullOrEmpty(startTime))
        {
            embedUrl += $"?start={startTime}";
        }

        string parsedAttributes = AttributeParser.Parse(attributes).ToHtmlAttributes();
        var attributesHtml = string.IsNullOrEmpty(parsedAttributes) ? "" : $" {parsedAttributes}";

        // Generate responsive iframe wrapper
        return $"<div class=\"video-container\"><iframe src=\"{embedUrl}\" frameborder=\"0\" allow=\"accelerometer; autoplay; clipboard-write; encrypted-media; gyroscope; picture-in-picture\" allowfullscreen{attributesHtml}></iframe></div>";
    }

    private string GenerateVimeoEmbed(string videoId, string originalUrl, string attributes)
    {
        // Extract start time from URL (#t= parameter)
        var startTime = ExtractStartTime(originalUrl, "#t=");
        
        // Build embed URL
        var embedUrl = $"https://player.vimeo.com/video/{videoId}";
        if (!string.IsNullOrEmpty(startTime))
        {
            embedUrl += $"#t={startTime}";
        }

        string parsedAttributes = AttributeParser.Parse(attributes).ToHtmlAttributes();
        var attributesHtml = string.IsNullOrEmpty(parsedAttributes) ? "" : $" {parsedAttributes}";

        // Generate responsive iframe wrapper
        return $"<div class=\"video-container\"><iframe src=\"{embedUrl}\" frameborder=\"0\" allow=\"autoplay; fullscreen; picture-in-picture\" allowfullscreen{attributesHtml}></iframe></div>";
    }

    private string GenerateLocalVideoEmbed(string src, string attributes)
    {
        string finalSrc = src;

        // Handle asset copying for local videos
        if (_copyAssets && !string.IsNullOrEmpty(_inputDirectory) && !string.IsNullOrEmpty(_outputDirectory) && IsLocalPath(src))
        {
            string sourcePath = Path.GetFullPath(Path.Combine(_inputDirectory, src));
            string destinationFileName = Path.GetFileName(sourcePath);
            string destinationPath = Path.Combine(_outputDirectory, "assets", destinationFileName);

            if (File.Exists(sourcePath))
            {
                FileHandler.CopyFile(sourcePath, destinationPath);
                finalSrc = $"assets/{destinationFileName}";
            }
        }

        string parsedAttributes = AttributeParser.Parse(attributes).ToHtmlAttributes();
        var attributesHtml = string.IsNullOrEmpty(parsedAttributes) ? "" : $" {parsedAttributes}";

        // Generate HTML5 video tag with responsive wrapper
        return $"<div class=\"video-container\"><video controls{attributesHtml}><source src=\"{finalSrc}\" type=\"video/{GetVideoMimeType(finalSrc)}\">Your browser does not support the video tag.</video></div>";
    }

    private string ExtractStartTime(string url, string parameterPrefix)
    {
        if (string.IsNullOrEmpty(url))
            return string.Empty;

        var index = url.IndexOf(parameterPrefix, StringComparison.OrdinalIgnoreCase);
        if (index == -1)
            return string.Empty;

        var startIndex = index + parameterPrefix.Length;
        var endIndex = url.IndexOf('&', startIndex);
        if (endIndex == -1)
            endIndex = url.IndexOf('#', startIndex);
        if (endIndex == -1)
            endIndex = url.Length;

        var timeValue = url.Substring(startIndex, endIndex - startIndex);
        
        // Convert time formats (e.g., "1m30s" to "90", or "123" to "123")
        return NormalizeTimeValue(timeValue);
    }

    private string NormalizeTimeValue(string timeValue)
    {
        if (string.IsNullOrEmpty(timeValue))
            return string.Empty;

        // If it's already just a number, return it
        if (int.TryParse(timeValue, out _))
            return timeValue;

        // Try to parse formats like "1m30s", "1h2m3s", etc.
        int totalSeconds = 0;
        var remaining = timeValue;

        // Extract hours
        var hourMatch = Regex.Match(remaining, @"(\d+)h", RegexOptions.IgnoreCase);
        if (hourMatch.Success)
        {
            totalSeconds += int.Parse(hourMatch.Groups[1].Value) * 3600;
            remaining = remaining.Replace(hourMatch.Value, "");
        }

        // Extract minutes
        var minuteMatch = Regex.Match(remaining, @"(\d+)m", RegexOptions.IgnoreCase);
        if (minuteMatch.Success)
        {
            totalSeconds += int.Parse(minuteMatch.Groups[1].Value) * 60;
            remaining = remaining.Replace(minuteMatch.Value, "");
        }

        // Extract seconds
        var secondMatch = Regex.Match(remaining, @"(\d+)s", RegexOptions.IgnoreCase);
        if (secondMatch.Success)
        {
            totalSeconds += int.Parse(secondMatch.Groups[1].Value);
        }
        else if (int.TryParse(remaining, out var seconds))
        {
            totalSeconds += seconds;
        }

        return totalSeconds > 0 ? totalSeconds.ToString() : timeValue;
    }

    private string GetVideoMimeType(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        return extension switch
        {
            ".mp4" => "mp4",
            ".webm" => "webm",
            ".ogg" or ".ogv" => "ogg",
            ".mov" => "quicktime",
            _ => "mp4"
        };
    }

    private static bool IsLocalPath(string path)
    {
        return !path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && 
               !path.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && 
               !path.StartsWith("www.", StringComparison.OrdinalIgnoreCase);
    }
}

