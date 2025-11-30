using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Marky.Rules;
using Marky.Utils;

namespace Marky.States
{
    public class InTabbedCodeBlockState : IState
    {
        // Matches opening fence: ```lang
        private static readonly Regex FenceInfoRegex =
            new(@"^(\s*)```(?<info>.*)$", RegexOptions.Compiled);

        // Matches closing fence: ```
        private static readonly Regex ClosingFenceRegex =
            new(@"^\s*```\s*$", RegexOptions.Compiled);

        // Matches the closing fence for tabbed block: ```
        private static readonly Regex TabbedClosingFenceRegex =
            new(@"^\s*```\s*$", RegexOptions.Compiled);

        private readonly List<TabbedCodeBlock> _codeBlocks = new();
        private TabbedCodeBlock? _currentBlock;

        private class TabbedCodeBlock
        {
            public string Language { get; set; } = string.Empty;
            public string DisplayName { get; set; } = string.Empty;
            public List<string> Content { get; set; } = new();
            public AttributeList Attributes { get; set; } = new();
            public ISet<int>? HighlightLines { get; set; }
        }

        public void EnterState(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            // Close any open paragraph before starting the tabbed code block
            converter.FlushParagraphBuffer(htmlBody);

            // Mark that tabbed code blocks are present
            converter.HasTabbedCodeBlocks = true;

            // Initialize state
            _codeBlocks.Clear();
            _currentBlock = null;
        }

        public void ProcessLine(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            // Check if this is an opening fence for a nested code block (check this first)
            var fenceMatch = FenceInfoRegex.Match(line);
            if (fenceMatch.Success)
            {
                // Parse the opening fence line to extract language + attrs
                var info = fenceMatch.Groups["info"].Value?.Trim() ?? string.Empty;

                // Skip if this is the opening "tabs" fence - it's not a code block, just the container marker
                if (info.Equals("tabs", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                // Close previous block if exists
                if (_currentBlock != null)
                {
                    _codeBlocks.Add(_currentBlock);
                }

                string lang = string.Empty;
                var userAttrs = new AttributeList();
                ISet<int>? highlightLines = null;

                if (!string.IsNullOrEmpty(info))
                {
                    // pattern:   lang?  {attrs}?
                    var infoMatch = Regex.Match(info, @"^(?<lang>\S+)?\s*(\{(?<attrs>.*)\})?\s*$");
                    if (infoMatch.Success)
                    {
                        if (infoMatch.Groups["lang"].Success)
                            lang = infoMatch.Groups["lang"].Value;

                        if (infoMatch.Groups["attrs"].Success)
                        {
                            var attrsRaw = infoMatch.Groups["attrs"].Value;
                            highlightLines = ParseHighlightLines(attrsRaw);

                            if (highlightLines == null)
                            {
                                try
                                {
                                    userAttrs = AttributeParser.Parse(attrsRaw);
                                }
                                catch
                                {
                                    userAttrs = new AttributeList();
                                }
                            }
                        }
                    }
                }

                // Normalize/sanitize language
                string sanitizedLang = string.Empty;
                if (!string.IsNullOrWhiteSpace(lang))
                {
                    var langToken = lang.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)[0];
                    sanitizedLang = Regex.Replace(langToken.ToLowerInvariant(), @"[^a-z0-9_\-]", string.Empty);
                }

                // Create new code block
                _currentBlock = new TabbedCodeBlock
                {
                    Language = sanitizedLang,
                    DisplayName = GetLanguageDisplayName(sanitizedLang),
                    Attributes = userAttrs,
                    HighlightLines = highlightLines
                };

                return;
            }

            // Check if this is a closing fence for a nested code block
            if (ClosingFenceRegex.IsMatch(line))
            {
                if (_currentBlock != null)
                {
                    _codeBlocks.Add(_currentBlock);
                    _currentBlock = null;
                }
                return;
            }

            // Check if this is the closing fence for the entire tabbed block
            // Only close if we're not currently inside a nested code block and we have at least one code block
            if (TabbedClosingFenceRegex.IsMatch(line) && _currentBlock == null && _codeBlocks.Count > 0)
            {
                // Generate HTML and exit
                GenerateTabbedCodeBlockHtml(htmlBody);
                // Clear code blocks so ExitState doesn't regenerate
                _codeBlocks.Clear();
                converter.TransitionToState(BlockState.None, string.Empty, htmlBody);
                return;
            }

            // Otherwise, treat as content line inside the current code block
            if (_currentBlock != null)
            {
                _currentBlock.Content.Add(line);
            }
            // If _currentBlock is null and we reach here, it means we're between code blocks
            // This shouldn't happen in valid markdown, but if it does, we should ignore it
        }

        public void ExitState(MarkdownConverter converter, List<string> htmlBody)
        {
            // If we leave the state without a closing fence (EOF), close current block and generate HTML
            if (_currentBlock != null)
            {
                _codeBlocks.Add(_currentBlock);
                _currentBlock = null;
            }

            if (_codeBlocks.Count > 0)
            {
                GenerateTabbedCodeBlockHtml(htmlBody);
                _codeBlocks.Clear();
            }
            
            // Don't flush paragraph buffer here - let the next state handle it
            // This ensures text between blocks is properly processed
        }

        private void GenerateTabbedCodeBlockHtml(List<string> htmlBody)
        {
            if (_codeBlocks.Count == 0)
                return;

            // Inject JavaScript and CSS inline (for direct converter usage)
            // HtmlBuilder will also inject via metadata flag for full HTML documents
            InjectTabbedCodeBlockScript(htmlBody);

            var sb = new StringBuilder();
            var tabId = $"tabbed-code-{Guid.NewGuid():N}";

            // Generate container
            sb.Append($"<div class=\"tabbed-code-block\" id=\"{tabId}\">\n");
            sb.Append("  <div class=\"tabbed-code-tabs\">\n");

            // Generate tab buttons
            for (int i = 0; i < _codeBlocks.Count; i++)
            {
                var block = _codeBlocks[i];
                var isActive = i == 0 ? "active" : "";
                var tabButtonId = $"{tabId}-tab-{i}";
                var tabContentId = $"{tabId}-content-{i}";

                sb.Append($"    <button class=\"tabbed-code-tab {isActive}\" ");
                sb.Append($"data-tab-target=\"{tabContentId}\" ");
                sb.Append($"onclick=\"switchTabbedCode('{tabId}', '{tabContentId}')\">");
                sb.Append(System.Security.SecurityElement.Escape(block.DisplayName));
                sb.Append("</button>\n");
            }

            sb.Append("  </div>\n");
            sb.Append("  <div class=\"tabbed-code-contents\">\n");

            // Generate code block contents
            for (int i = 0; i < _codeBlocks.Count; i++)
                {
                var block = _codeBlocks[i];
                var isActive = i == 0 ? "active" : "";
                var tabContentId = $"{tabId}-content-{i}";

                // Build <pre> attributes
                var preAttrs = new AttributeList
                {
                    Id = block.Attributes.Id
                };
                foreach (var kv in block.Attributes.Attributes)
                {
                    preAttrs.Attributes[kv.Key] = kv.Value;
                }

                // Build <code> attributes
                var codeAttrs = new AttributeList();
                if (!string.IsNullOrEmpty(block.Language))
                {
                    codeAttrs.Classes.Add($"language-{block.Language}");
                }
                foreach (var cls in block.Attributes.Classes)
                {
                    if (!codeAttrs.Classes.Contains(cls))
                        codeAttrs.Classes.Add(cls);
                }

                var preAttrString = preAttrs.ToHtmlAttributes();
                var codeAttrString = codeAttrs.ToHtmlAttributes();

                sb.Append($"    <div class=\"tabbed-code-content {isActive}\" id=\"{tabContentId}\">\n");
                sb.Append("      <pre");
                if (!string.IsNullOrEmpty(preAttrString))
                {
                    sb.Append(' ');
                    sb.Append(preAttrString);
                }
                sb.Append("><code");
                if (!string.IsNullOrEmpty(codeAttrString))
                {
                    sb.Append(' ');
                    sb.Append(codeAttrString);
                }
                sb.Append(">");

                // Add content with proper escaping and line highlighting
                var content = ProcessCodeBlockContent(block);
                sb.Append(content);

                sb.Append("\n</code></pre>\n");
                sb.Append("    </div>\n");
            }

            sb.Append("  </div>\n");
            sb.Append("</div>");

            htmlBody.Add(sb.ToString());
        }

        private static void InjectTabbedCodeBlockScript(List<string> htmlBody)
        {
            var script = "<script>\n" +
"(function() {\n" +
"  if (typeof window.switchTabbedCode !== 'undefined') return;\n" +
"  \n" +
"  window.switchTabbedCode = function(containerId, targetContentId) {\n" +
"    var container = document.getElementById(containerId);\n" +
"    if (!container) return;\n" +
"    \n" +
"    // Hide all content divs\n" +
"    var contents = container.querySelectorAll('.tabbed-code-content');\n" +
"    contents.forEach(function(content) {\n" +
"      content.classList.remove('active');\n" +
"    });\n" +
"    \n" +
"    // Remove active class from all tabs\n" +
"    var tabs = container.querySelectorAll('.tabbed-code-tab');\n" +
"    tabs.forEach(function(tab) {\n" +
"      tab.classList.remove('active');\n" +
"    });\n" +
"    \n" +
"    // Show target content\n" +
"    var targetContent = document.getElementById(targetContentId);\n" +
"    if (targetContent) {\n" +
"      targetContent.classList.add('active');\n" +
"    }\n" +
"    \n" +
"    // Activate clicked tab\n" +
"    var clickedTab = container.querySelector('[data-tab-target=\"' + targetContentId + '\"]');\n" +
"    if (clickedTab) {\n" +
"      clickedTab.classList.add('active');\n" +
"    }\n" +
"  };\n" +
"})();\n" +
"</script>\n" +
"<style>\n" +
".tabbed-code-block {\n" +
"  margin: 1em 0;\n" +
"  border: 1px solid #e1e4e8;\n" +
"  border-radius: 6px;\n" +
"  overflow: hidden;\n" +
"}\n" +
".tabbed-code-tabs {\n" +
"  display: flex;\n" +
"  background-color: #f6f8fa;\n" +
"  border-bottom: 1px solid #e1e4e8;\n" +
"  overflow-x: auto;\n" +
"}\n" +
".tabbed-code-tab {\n" +
"  padding: 8px 16px;\n" +
"  background: none;\n" +
"  border: none;\n" +
"  border-bottom: 2px solid transparent;\n" +
"  cursor: pointer;\n" +
"  font-size: 14px;\n" +
"  color: #586069;\n" +
"  white-space: nowrap;\n" +
"  transition: all 0.2s;\n" +
"}\n" +
".tabbed-code-tab:hover {\n" +
"  color: #24292e;\n" +
"  background-color: #e1e4e8;\n" +
"}\n" +
".tabbed-code-tab.active {\n" +
"  color: #24292e;\n" +
"  border-bottom-color: #f9826c;\n" +
"  font-weight: 500;\n" +
"}\n" +
".tabbed-code-contents {\n" +
"  position: relative;\n" +
"}\n" +
".tabbed-code-content {\n" +
"  display: none;\n" +
"}\n" +
".tabbed-code-content.active {\n" +
"  display: block;\n" +
"}\n" +
".tabbed-code-content pre {\n" +
"  margin: 0;\n" +
"  border-radius: 0;\n" +
"}\n" +
"@media (max-width: 768px) {\n" +
"  .tabbed-code-tabs {\n" +
"    flex-wrap: wrap;\n" +
"  }\n" +
"  .tabbed-code-tab {\n" +
"    flex: 1 1 auto;\n" +
"    min-width: 80px;\n" +
"  }\n" +
"}\n" +
"</style>";

            htmlBody.Add(script);
        }

        private string ProcessCodeBlockContent(TabbedCodeBlock block)
        {
            if (block.Content.Count == 0)
                return "\n";

            var sb = new StringBuilder();
            bool isDiffLanguage = !string.IsNullOrEmpty(block.Language) &&
                (block.Language.Equals("diff", StringComparison.OrdinalIgnoreCase) ||
                 block.Language.Equals("patch", StringComparison.OrdinalIgnoreCase));

            for (int i = 0; i < block.Content.Count; i++)
            {
                var line = block.Content[i];
                var lineNumber = i + 1;

                if (i > 0)
                    sb.Append('\n');

                bool isHighlighted = block.HighlightLines != null &&
                    block.HighlightLines.Contains(lineNumber);

                if (isDiffLanguage)
                {
                    string display = line ?? string.Empty;
                    bool isEscapedLiteral = display.Length >= 2 &&
                        display[0] == '\\' &&
                        (display[1] == '+' || display[1] == '-');

                    bool isAdded = false;
                    bool isRemoved = false;

                    if (!isEscapedLiteral && display.Length > 0)
                    {
                        char firstChar = display[0];
                        if (firstChar == '+')
                        {
                            isAdded = true;
                            display = display.Substring(1);
                        }
                        else if (firstChar == '-')
                        {
                            isRemoved = true;
                            display = display.Substring(1);
                        }
                    }

                    if (isEscapedLiteral)
                    {
                        display = display.Substring(1);
                    }

                    var cssClass = "code-line";
                    if (isAdded) cssClass += " added";
                    if (isRemoved) cssClass += " removed";
                    if (isHighlighted) cssClass += " highlighted";

                    var encoded = System.Security.SecurityElement.Escape(display);
                    sb.Append("<span class=\"")
                      .Append(cssClass)
                      .Append("\">")
                      .Append(encoded)
                      .Append("</span>");
                }
                else
                {
                    var encoded = System.Security.SecurityElement.Escape(line);
                    if (isHighlighted)
                    {
                        sb.Append("<span class=\"highlighted\">")
                          .Append(encoded)
                          .Append("</span>");
                    }
                    else
                    {
                        sb.Append(encoded);
                    }
                }
            }

            return sb.ToString();
        }

        private static string GetLanguageDisplayName(string lang)
        {
            if (string.IsNullOrEmpty(lang))
                return "Code";

            // Map common language codes to display names
            var displayNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "python", "Python" },
                { "py", "Python" },
                { "javascript", "JavaScript" },
                { "js", "JavaScript" },
                { "typescript", "TypeScript" },
                { "ts", "TypeScript" },
                { "csharp", "C#" },
                { "cs", "C#" },
                { "java", "Java" },
                { "cpp", "C++" },
                { "c", "C" },
                { "go", "Go" },
                { "rust", "Rust" },
                { "ruby", "Ruby" },
                { "php", "PHP" },
                { "swift", "Swift" },
                { "kotlin", "Kotlin" },
                { "html", "HTML" },
                { "css", "CSS" },
                { "sql", "SQL" },
                { "bash", "Bash" },
                { "shell", "Shell" },
                { "sh", "Shell" },
                { "json", "JSON" },
                { "xml", "XML" },
                { "yaml", "YAML" },
                { "yml", "YAML" },
                { "markdown", "Markdown" },
                { "md", "Markdown" }
            };

            if (displayNames.TryGetValue(lang, out var displayName))
                return displayName;

            // Capitalize first letter as fallback
            if (lang.Length > 0)
                return char.ToUpperInvariant(lang[0]) + lang.Substring(1);

            return "Code";
        }

        private static ISet<int>? ParseHighlightLines(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return null;

            var result = new HashSet<int>();
            var hasValidLineNumber = false;

            foreach (var part in content.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (part.Contains('-'))
                {
                    var bits = part.Split('-', 2, StringSplitOptions.RemoveEmptyEntries);
                    if (bits.Length == 2 &&
                        int.TryParse(bits[0], out var start) &&
                        int.TryParse(bits[1], out var end) &&
                        start > 0 &&
                        end >= start)
                    {
                        for (var i = start; i <= end; i++)
                            result.Add(i);
                        hasValidLineNumber = true;
                    }
                    else
                    {
                        return null;
                    }
                }
                else if (int.TryParse(part, out var lineNo) && lineNo > 0)
                {
                    result.Add(lineNo);
                    hasValidLineNumber = true;
                }
                else
                {
                    return null;
                }
            }

            return hasValidLineNumber ? result : null;
        }
    }
}

