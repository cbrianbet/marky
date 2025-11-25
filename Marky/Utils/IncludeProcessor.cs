using System.Text.RegularExpressions;
using System.Text;

namespace Marky.Utils;

public class IncludeProcessor
{
    private readonly IContentLoader _contentLoader;
    // Regex to match {{include: path/to/file.md}}
    // Matches start of line, optional whitespace, {{include:, whitespace, path, whitespace, }}, end of line
    private static readonly Regex IncludeRegex = new Regex(@"^\s*\{\{include:\s*(.+?)\s*\}\}\s*$", RegexOptions.Compiled | RegexOptions.Multiline);

    public IncludeProcessor(IContentLoader contentLoader)
    {
        _contentLoader = contentLoader;
    }

    public string Process(string content, string basePath)
    {
        var visited = new HashSet<string>();
        // Normalize base path to handle relative paths correctly from the start
        var absoluteBasePath = Path.GetFullPath(basePath);
        // If basePath is a file, get its directory. If it's a directory, use it.
        // However, typically we pass the file path being processed. 
        // Let's assume basePath is the *file* currently being processed, or the root context.
        // If it's the root context (directory), we just use it.
        // But usually, includes are relative to the file they are in.
        // So Process needs to know the "Current File Path".
        
        // If 'basePath' is the initial entry file, we add it to visited to prevent self-inclusion immediately if referenced by full path (unlikely but possible).
        if (File.Exists(absoluteBasePath)) 
        {
            visited.Add(absoluteBasePath);
        }

        return ProcessRecursive(content, absoluteBasePath, visited);
    }

    private string ProcessRecursive(string content, string currentContextPath, HashSet<string> visited)
    {
        return IncludeRegex.Replace(content, match =>
        {
            var relativePath = match.Groups[1].Value;
            
            // Determine the directory of the current context file
            var currentDirectory = Directory.Exists(currentContextPath) 
                ? currentContextPath 
                : Path.GetDirectoryName(currentContextPath);

            if (string.IsNullOrEmpty(currentDirectory))
            {
                currentDirectory = Directory.GetCurrentDirectory();
            }

            var targetPath = Path.GetFullPath(Path.Combine(currentDirectory, relativePath));

            if (visited.Contains(targetPath))
            {
                return $"<!-- Error: Circular dependency detected for '{relativePath}' -->";
            }

            if (!_contentLoader.Exists(targetPath))
            {
                return $"<!-- Error: Included file not found '{relativePath}' -->";
            }

            try
            {
                var includedContent = _contentLoader.ReadAllText(targetPath);
                
                // Create a new visited set for this branch to allow diamond dependencies 
                // (A includes B and C, both B and C include D - this is valid).
                // However, if A includes B, and B includes A, that's a cycle.
                // So we MUST pass the current visited set down.
                var newVisited = new HashSet<string>(visited) { targetPath };

                // Recursively process the included content
                // The context for the new content is the target file path
                return ProcessRecursive(includedContent, targetPath, newVisited);
            }
            catch (Exception ex)
            {
                return $"<!-- Error reading file '{relativePath}': {ex.Message} -->";
            }
        });
    }
}
