using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Marky.Rules;
using Marky.Utils;

namespace Marky.States
{
    public class InFencedCodeBlockState : IState
    {
        // Matches opening fence: ```lang {attrs}
        // group "info" = everything after the ```
        private static readonly Regex FenceInfoRegex =
            new(@"^(\s*)```(?<info>.*)$", RegexOptions.Compiled);

        // Matches closing fence: ```
        private static readonly Regex ClosingFenceRegex =
            new(@"^\s*```\s*$", RegexOptions.Compiled);

        public void EnterState(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            // close any open paragraph before starting the code block
            converter.FlushParagraphBuffer(htmlBody);

            // Parse the opening fence line to extract language + attrs
            var info = string.Empty;
            var m = FenceInfoRegex.Match(line);
            if (m.Success)
            {
                info = m.Groups["info"].Value?.Trim() ?? string.Empty;
            }

            string lang = string.Empty;
            var userAttrs = new AttributeList();
            ISet<int>? highlightLines = null;

            if (!string.IsNullOrEmpty(info))
            {
                // pattern:   lang?  {attrs}?
                //   "csharp {.btn #id data-x=1}"
                //   "{.only-attrs}"
                //   "diff {2}" or "js {1,3-5}"
                var infoMatch = Regex.Match(info, @"^(?<lang>\S+)?\s*(\{(?<attrs>.*)\})?\s*$");
                if (infoMatch.Success)
                {
                    if (infoMatch.Groups["lang"].Success)
                        lang = infoMatch.Groups["lang"].Value;

                    if (infoMatch.Groups["attrs"].Success)
                    {
                        var attrsRaw = infoMatch.Groups["attrs"].Value; // no braces

                        highlightLines = ParseHighlightLines(attrsRaw);

                        // If not highlight lines, parse as attributes
                        if (highlightLines == null)
                        {
                            try
                            {
                                userAttrs = AttributeParser.Parse(attrsRaw);
                            }
                            catch
                            {
                                userAttrs = new AttributeList(); // ignore malformed
                            }
                        }
                    }
                }
            }

            // Normalize/sanitize language and store in converter.CodeBlockLanguage
            converter.CodeBlockLanguage = null;
            if (!string.IsNullOrWhiteSpace(lang))
            {
                var langToken = lang.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)[0];
                var sanitizedLang = Regex.Replace(langToken.ToLowerInvariant(), @"[^a-z0-9_\-]", string.Empty);
                if (!string.IsNullOrEmpty(sanitizedLang))
                {
                    converter.CodeBlockLanguage = sanitizedLang;
                }
            }

            // Initialize highlight lines and line number counter
            converter.CodeBlockHighlightedLines = highlightLines;
            converter.CodeBlockLineNumber = 0;

            // Build <pre> attributes: id + key/value attributes (no classes)
            var preAttrs = new AttributeList
            {
                Id = userAttrs.Id
            };
            foreach (var kv in userAttrs.Attributes)
            {
                preAttrs.Attributes[kv.Key] = kv.Value;
            }

            // Build <code> attributes: language-xxx + user classes
            var codeAttrs = new AttributeList();
            if (!string.IsNullOrEmpty(converter.CodeBlockLanguage))
            {
                codeAttrs.Classes.Add($"language-{converter.CodeBlockLanguage}");
            }
            foreach (var cls in userAttrs.Classes)
            {
                if (!codeAttrs.Classes.Contains(cls))
                    codeAttrs.Classes.Add(cls);
            }

            var preAttrString = preAttrs.ToHtmlAttributes();
            var codeAttrString = codeAttrs.ToHtmlAttributes();

            var sb = new StringBuilder();
            sb.Append("<pre");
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

            // Start the code block; subsequent lines will be appended into this entry
            htmlBody.Add(sb.ToString());
        }

        public void ProcessLine(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            // If we hit a closing fence, close the code block and go back to None
            if (ClosingFenceRegex.IsMatch(line))
            {
                CloseIfNeeded(htmlBody);
                converter.TransitionToState(BlockState.None, string.Empty, htmlBody);
                return;
            }

            // Otherwise, treat as content line inside the block
            converter.HandleFencedCodeBlockLogic(line, htmlBody);
        }

        public void ExitState(MarkdownConverter converter, List<string> htmlBody)
        {
            
            converter.CodeBlockHighlightedLines = null;
            converter.CodeBlockLineNumber = 0;
            // If we leave the state without a closing fence (EOF), close tags here
            CloseIfNeeded(htmlBody);
        }
            
        

        private static void CloseIfNeeded(List<string> htmlBody)
        {
            if (!htmlBody.Any())
                return;

            var last = htmlBody[htmlBody.Count - 1];

            // If we already closed this block, do nothing
            if (last.EndsWith("</code></pre>", StringComparison.Ordinal))
                return;

            // NOTE: add newline before closing tags to match tests:
            // empty block => <pre><code>\n</code></pre>
            htmlBody[htmlBody.Count - 1] = last + "\n</code></pre>";
        }

        /// <summary>
        /// Parse highlight line numbers from the content inside braces.
        /// Returns a set of line numbers if the content looks like line numbers (e.g., "2", "1,3-5"),
        /// otherwise returns null (indicating it should be parsed as attributes).
        /// </summary>
        private static ISet<int>? ParseHighlightLines(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
                return null;

            var result = new HashSet<int>();
            var hasValidLineNumber = false;

            foreach (var part in content.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                // ranges: 2-4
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
                        // Invalid range format, not line numbers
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
                    // Contains non-numeric content, not line numbers
                    return null;
                }
            }

            return hasValidLineNumber ? result : null;
        }

    }
}
