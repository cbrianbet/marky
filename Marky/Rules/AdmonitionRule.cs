using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Marky
{
    public class AdmonitionRule : IParseRule
    {
        private static readonly Regex AdmonitionStartRegex = new(
            @"^!!!\s+(\w+)(?:\s+""([^""]*)"")?$",
            RegexOptions.Compiled
        );

        private static readonly Regex AdmonitionEndRegex = new(
            @"^!!!\s*$",
            RegexOptions.Compiled
        );

        private readonly List<string> _contentLines = new();
        private string _type = string.Empty;
        private string _title = string.Empty;
        private bool _inAdmonition = false;

        public string Apply(string markdown)
        {
            return markdown;
        }

        public bool ShouldParse(string line)
        {
            return AdmonitionStartRegex.IsMatch(line.Trim()) || _inAdmonition;
        }

        public void Parse(string line, HtmlBuilder builder, List<string> context)
        {
            var trimmed = line.Trim();

            if (!_inAdmonition && AdmonitionStartRegex.IsMatch(trimmed))
            {
                StartAdmonition(trimmed);
            }
            else if (_inAdmonition && AdmonitionEndRegex.IsMatch(trimmed))
            {
                EndAdmonition(builder);
            }
            else if (_inAdmonition)
            {
                var content = line.StartsWith("    ") ? line.Substring(4) : line;
                _contentLines.Add(content);
            }
        }

        public bool ShouldContinue(string nextLine)
        {
            return _inAdmonition || AdmonitionStartRegex.IsMatch(nextLine.Trim());
        }

        public bool ShouldParseInBlock(string line) => _inAdmonition;

        private void StartAdmonition(string line)
        {
            var match = AdmonitionStartRegex.Match(line.Trim());
            if (match.Success)
            {
                _type = match.Groups[1].Value.ToLower();
                _title = match.Groups[2].Success ? match.Groups[2].Value : GetDefaultTitle(_type);
                _inAdmonition = true;
                _contentLines.Clear();
            }
        }

        private void EndAdmonition(HtmlBuilder builder)
        {
            if (_contentLines.Any())
            {
                var html = BuildAdmonitionHtml();
                builder.AppendBody(html);
            }
            Reset();
        }

        private string BuildAdmonitionHtml()
        {
            var sb = new StringBuilder();
            sb.AppendLine($"<div class=\"admonition {_type}\">");
            sb.AppendLine($"  <p class=\"admonition-title\">{EscapeHtml(_title)}</p>");
            sb.AppendLine("  <div class=\"admonition-content\">");
            
            foreach (var contentLine in _contentLines)
            {
                if (!string.IsNullOrWhiteSpace(contentLine))
                {
                    sb.AppendLine($"    <p>{EscapeHtml(contentLine)}</p>");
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

        private string EscapeHtml(string text)
        {
            return System.Net.WebUtility.HtmlEncode(text);
        }

        private void Reset()
        {
            _inAdmonition = false;
            _type = string.Empty;
            _title = string.Empty;
            _contentLines.Clear();
        }

        public static bool IsAdmonitionBlock(string line)
        {
            return AdmonitionStartRegex.IsMatch(line.Trim()) || AdmonitionEndRegex.IsMatch(line.Trim());
        }
    }
}