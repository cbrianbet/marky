using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Marky.Utils;

/// <summary>
/// Processes HTML content to handle asset links according to offline or embedding rules.
/// </summary>
public class HtmlAssetProcessor
{
    private readonly AssetManager _assetManager;
    private readonly bool _embedAssets;
    private readonly bool _offlineMode;

    public HtmlAssetProcessor(AssetManager assetManager, bool embedAssets, bool offlineMode)
    {
        _assetManager = assetManager;
        _embedAssets = embedAssets;
        _offlineMode = offlineMode;
    }

    /// <summary>
    /// Scans the HTML for asset references and processes them.
    /// </summary>
    /// <param name="html">The raw HTML content.</param>
    /// <returns>The processed HTML with updated asset links.</returns>
    public async Task<string> ProcessHtmlAsync(string html)
    {
        if (!_embedAssets && !_offlineMode)
        {
            return html;
        }

        // We will look for src="..." attributes. 
        // We are targeting primarily images: <img src="..."> and scripts: <script src="...">
        // And potentially source tags: <source src="...">
        var regex = new Regex("src\\s*=\\s*\"([^\"]+)\"", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        var matches = regex.Matches(html);
        
        // We need to process matches and determine replacements.
        // Since replacements are async, we collect tasks.
        var replacementTasks = new List<Task<(int Index, int Length, string? NewValue)>>();

        foreach (Match match in matches)
        {
            var url = match.Groups[1].Value;
            var fullMatchValue = match.Value; // e.g. src="http://..."
            var index = match.Index;
            var length = match.Length;

            // We assume the group 1 is the URL. 
            // We need to identify if this URL needs processing.
            // If it's a local file and we are only doing offline mode (not embed), we might skip it?
            // AssetManager.IsRemoteUrl checks this.
            
            // However, for EmbedAssets, we might want to embed local files too?
            // The AssetManager.GetBase64Async logic I wrote handles local files too.

            replacementTasks.Add(Task.Run(async () =>
            {
                string newUrl = url;
                if (_embedAssets)
                {
                    newUrl = await _assetManager.GetBase64Async(url);
                }
                else if (_offlineMode)
                {
                    newUrl = await _assetManager.DownloadAssetAsync(url);
                }

                if (newUrl != url)
                {
                    // We reconstruct the attribute: src="newUrl"
                    // We rely on the regex match structure matching the full attribute.
                    return (index, length, (string?)$"src=\"{newUrl}\"");
                }
                return (-1, -1, (string?)null);
            }));
        }

        var results = await Task.WhenAll(replacementTasks);

        // Sort by index descending to replace without invalidating other indices
        var replacements = results
            .Where(r => r.NewValue != null)
            .OrderByDescending(r => r.Index)
            .ToList();

        if (replacements.Count == 0)
        {
            return html;
        }

        var sb = new StringBuilder(html);
        foreach (var (index, length, newValue) in replacements)
        {
            sb.Remove(index, length);
            sb.Insert(index, newValue);
        }

        return sb.ToString();
    }
}
