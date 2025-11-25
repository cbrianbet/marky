using System.Collections.Generic;
using System.Text;

namespace Marky.States
{
    internal class InAdmonitionState : IState
    {
        private readonly List<string> _admonitionLines = new List<string>();

        public void EnterState(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            _admonitionLines.Add(line);
        }

        public void ProcessLine(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            _admonitionLines.Add(line);
            
            // Check if admonition block ended
            if (line.Trim() == "!!!")
            {
                ExitState(converter, htmlBody);
                converter.TransitionToState(BlockState.None, line, htmlBody);
            }
        }

        public void ExitState(MarkdownConverter converter, List<string> htmlBody)
        {
            if (_admonitionLines.Count > 0)
            {
                // Process the admonition block directly without HtmlBuilder
                var admonitionHtml = ProcessAdmonitionDirectly(_admonitionLines);
                if (!string.IsNullOrEmpty(admonitionHtml))
                {
                    htmlBody.Add(admonitionHtml);
                }
            }
            _admonitionLines.Clear();
        }

        private string ProcessAdmonitionDirectly(List<string> lines)
        {
            if (lines.Count == 0) return string.Empty;

            // Parse the first line to get type and title
            var firstLine = lines[0].Trim();
            if (!firstLine.StartsWith("!!!")) return string.Empty;

            var parts = firstLine.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) return string.Empty;

            var type = parts[1];
            string title = GetDefaultTitle(type);

            // Check for custom title in quotes
            if (firstLine.Contains("\""))
            {
                var startQuote = firstLine.IndexOf('"');
                var endQuote = firstLine.LastIndexOf('"');
                if (endQuote > startQuote)
                {
                    title = firstLine.Substring(startQuote + 1, endQuote - startQuote - 1);
                }
            }

            // Collect content lines (skip first and last lines)
            var contentLines = new List<string>();
            for (int i = 1; i < lines.Count - 1; i++)
            {
                var line = lines[i];
                // Remove 4-space indentation
                if (line.StartsWith("    "))
                {
                    contentLines.Add(line.Substring(4));
                }
                else
                {
                    contentLines.Add(line);
                }
            }

            // Build HTML directly
            var sb = new StringBuilder();
            sb.AppendLine($"<div class=\"admonition {type}\">");
            sb.AppendLine($"  <p class=\"admonition-title\">{System.Net.WebUtility.HtmlEncode(title)}</p>");
            sb.AppendLine("  <div class=\"admonition-content\">");
            
            foreach (var contentLine in contentLines)
            {
                if (!string.IsNullOrWhiteSpace(contentLine))
                {
                    sb.AppendLine($"    <p>{System.Net.WebUtility.HtmlEncode(contentLine)}</p>");
                }
            }
            
            sb.AppendLine("  </div>");
            sb.AppendLine("</div>");
            
            return sb.ToString();
        }

        private string GetDefaultTitle(string type)
        {
            return type.ToLower() switch
            {
                "note" => "Note",
                "tip" => "Tip", 
                "warning" => "Warning",
                "danger" => "Danger",
                "info" => "Information",
                "success" => "Success",
                _ => char.ToUpper(type[0]) + type.Substring(1)
            };
        }
    }
}