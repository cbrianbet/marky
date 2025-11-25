using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace Marky.Utils;

/// <summary>
/// Manages the downloading and processing of external assets.
/// </summary>
public class AssetManager
{
    private readonly HttpClient _httpClient;
    private readonly string _assetsDirectory;
    private readonly string _inputDirectory;

    public AssetManager(string baseOutputDirectory, string inputDirectory, HttpClient? httpClient = null)
    {
        _httpClient = httpClient ?? new HttpClient();
        _assetsDirectory = Path.Combine(baseOutputDirectory, "assets");
        _inputDirectory = inputDirectory;
    }

    /// <summary>
    /// Downloads an asset from a URL to a local file.
    /// </summary>
    /// <param name="url">The URL of the asset.</param>
    /// <returns>The relative path to the downloaded asset, or the original URL if download fails.</returns>
    public async Task<string> DownloadAssetAsync(string url)
    {
        if (!IsRemoteUrl(url))
        {
            return url;
        }

        try
        {
            if (!Directory.Exists(_assetsDirectory))
            {
                Directory.CreateDirectory(_assetsDirectory);
            }

            var fileName = GetFileNameFromUrl(url);
            var localPath = Path.Combine(_assetsDirectory, fileName);

            // Handle duplicate filenames by prepending a hash or timestamp if needed
            // For simplicity, we'll just overwrite or assume unique names for now, 
            // but a better approach is to check existence.
            if (File.Exists(localPath))
            {
                var ext = Path.GetExtension(fileName);
                var name = Path.GetFileNameWithoutExtension(fileName);
                var guid = Guid.NewGuid().ToString().Substring(0, 6);
                fileName = $"{name}_{guid}{ext}";
                localPath = Path.Combine(_assetsDirectory, fileName);
            }

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var data = await response.Content.ReadAsByteArrayAsync();
            await File.WriteAllBytesAsync(localPath, data);

            return $"assets/{fileName}";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to download asset '{url}'. Error: {ex.Message}");
            return url;
        }
    }

    /// <summary>
    /// Fetches an asset and converts it to a Base64 Data URI.
    /// </summary>
    /// <param name="url">The URL of the asset.</param>
    /// <returns>The Base64 Data URI, or the original URL if fetching fails.</returns>
    public async Task<string> GetBase64Async(string url)
    {
        // If it's already a local file, we can read it directly
        if (!IsRemoteUrl(url))
        {
            var path = Path.IsPathRooted(url) ? url : Path.Combine(_inputDirectory, url);
            
            if (File.Exists(path))
            {
                try 
                {
                    var bytes = await File.ReadAllBytesAsync(path);
                    var mimeType = GetMimeType(path);
                    return $"data:{mimeType};base64,{Convert.ToBase64String(bytes)}";
                }
                catch
                {
                    return url;
                }
            }
            return url;
        }

        try
        {
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var data = await response.Content.ReadAsByteArrayAsync();
            var mimeType = response.Content.Headers.ContentType?.MediaType ?? GetMimeType(url);
            
            return $"data:{mimeType};base64,{Convert.ToBase64String(data)}";
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Warning: Failed to fetch asset for embedding '{url}'. Error: {ex.Message}");
            return url;
        }
    }

    private bool IsRemoteUrl(string url)
    {
        return url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || 
               url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    }

    private string GetFileNameFromUrl(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return Path.GetFileName(uri.LocalPath);
        }
        return Path.GetFileName(url);
    }

    private string GetMimeType(string filename)
    {
        var ext = Path.GetExtension(filename).ToLowerInvariant();
        return ext switch
        {
            ".png" => "image/png",
            ".jpg" => "image/jpeg",
            ".jpeg" => "image/jpeg",
            ".gif" => "image/gif",
            ".svg" => "image/svg+xml",
            ".webp" => "image/webp",
            ".css" => "text/css",
            ".js" => "application/javascript",
            _ => "application/octet-stream"
        };
    }
}
