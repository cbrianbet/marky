using System.Text;

namespace Marky;

public class NavigationGenerator
{
    public string GenerateNavigation(string rootDirectory, string currentFileRelativePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<nav class=\"sidebar\">");
        sb.AppendLine("  <ul>");
        
        GenerateRecursive(rootDirectory, rootDirectory, sb, currentFileRelativePath);
        
        sb.AppendLine("  </ul>");
        sb.AppendLine("</nav>");
        return sb.ToString();
    }

    private void GenerateRecursive(string root, string currentDir, StringBuilder sb, string currentFileRelativePath)
    {
        // Files
        foreach (var file in Directory.GetFiles(currentDir, "*.md").OrderBy(f => f))
        {
            var relativePath = Path.GetRelativePath(root, file);
            var htmlPath = Path.ChangeExtension(relativePath, ".html");
            var title = GetTitle(file);
            var isActive = relativePath == currentFileRelativePath ? " class=\"active\"" : "";
            
            // Calculate depth for relative linking
            var depth = currentFileRelativePath.Split(Path.DirectorySeparatorChar).Length - 1;
            var prefix = depth > 0 ? string.Concat(Enumerable.Repeat("../", depth)) : "./";
            var href = prefix + htmlPath;

            sb.AppendLine($"    <li><a href=\"{href}\"{isActive}>{title}</a></li>");
        }

        // Directories
        foreach (var dir in Directory.GetDirectories(currentDir).OrderBy(d => d))
        {
            var dirName = Path.GetFileName(dir);
            // Skip hidden directories
            if (dirName.StartsWith(".")) continue;

            sb.AppendLine($"    <li><strong>{dirName}</strong>");
            sb.AppendLine("      <ul>");
            GenerateRecursive(root, dir, sb, currentFileRelativePath);
            sb.AppendLine("      </ul>");
            sb.AppendLine("    </li>");
        }
    }

    private string GetTitle(string filePath)
    {
        // Try to read first H1
        try
        {
            foreach (var line in File.ReadLines(filePath))
            {
                if (line.StartsWith("# "))
                {
                    return line.Substring(2).Trim();
                }
            }
        }
        catch { }
        return Path.GetFileNameWithoutExtension(filePath);
    }
}
