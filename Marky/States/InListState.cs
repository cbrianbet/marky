using System.Text;
using System.Text.RegularExpressions;
using Marky.Rules;

namespace Marky.States
{
    internal class InListState : IState
    {
        public void ProcessLine(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            var rawLine = line ?? string.Empty;
            var trimmedLeft = rawLine.TrimStart();
            if (FencedCodeBlockRule.IsFencedCodeBlock(trimmedLeft))
            {
                // Finish any pending paragraph text inside the <li>
                converter.FlushParagraphBuffer(htmlBody);

                // Now enter fenced code state; we pass the trimmed fence line
                converter.TransitionToState(BlockState.InFencedCodeBlock, trimmedLeft, htmlBody);
                return;
            }
            // Check if it's a new list item
            if (line != null && (UnorderedListRule.IsUnorderedList(line) || OrderedListRule.IsOrderedList(line)))
            {
                converter.HandleListLogic(line, htmlBody);
                return;
            }

            // Allow blank lines (potential paragraph breaks within lists or loose lists)
            if (string.IsNullOrWhiteSpace(line))
            {
                return;
            }

            int lineIndent = GetLineIndentation(line);

            if (lineIndent >= 2) 
            {
                // Check for Code Block Start
                if (FencedCodeBlockRule.IsFencedCodeBlock(line))
                {
                    HandleNestedCodeBlock(converter, line, htmlBody);
                    return;
                }

                // Normal Text Continuation
                HandleContinuationText(converter, line, htmlBody);
                return;
            }

            converter.TransitionToState(BlockState.None, line, htmlBody);
            converter.ProcessLine(line, htmlBody);
        }

        private int GetLineIndentation(string line)
        {
            int indent = 0;
            foreach (char c in line)
            {
                if (c == ' ') indent++;
                else if (c == '\t') indent += 4;
                else break;
            }
            return indent;
        }

        private void HandleContinuationText(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            if (htmlBody.Count == 0) return;

            var lastIndex = htmlBody.Count - 1;
            var lastItem = htmlBody[lastIndex];
            var processedLine = converter.ApplyInlineRulesToContent(line.Trim());

            if (lastItem.EndsWith("</li>"))
            {
                // Inject into the last LI
                var inner = lastItem.Substring(0, lastItem.Length - 5);
                // Use a space or newline. Newline is safer for source formatting, but HTML treats both as space.
                htmlBody[lastIndex] = $"{inner}\n{processedLine}</li>";
            }
            else if (lastItem.EndsWith("</ul>") || lastItem.EndsWith("</ol>"))
            {
                // Last item was a nested list. Ideally we append to the parent LI, but it's closed.
                htmlBody.Add($"<p>{processedLine}</p>");
            }
            else
            {
                // Fallback, just append content? 
                htmlBody.Add($"<p>{processedLine}</p>");
            }
        }

        private void HandleNestedCodeBlock(MarkdownConverter converter, string firstLine, List<string> htmlBody)
        {
            var sb = new StringBuilder();
            sb.AppendLine(firstLine);
            
            // Consume lines until closing fence
            while (true)
            {
                var next = converter.PeekNextLine();
                
                // If EOF, break
                if (next == null) break;

                // Check if next line is the closing fence. 
                // We must consume it if it is.
                if (Regex.IsMatch(next, @"^\s*```\s*$"))
                {
                    converter.AdvanceLine(); // Consume closing fence
                    sb.AppendLine(next);
                    break;
                }
                
                converter.AdvanceLine();
                sb.AppendLine(next);
            }

            var rule = new FencedCodeBlockRule();
            var html = rule.Apply(sb.ToString());

            if (htmlBody.Count > 0 && htmlBody.Last().EndsWith("</li>"))
            {
                var lastItem = htmlBody.Last();
                var inner = lastItem.Substring(0, lastItem.Length - 5);
                htmlBody[htmlBody.Count - 1] = $"{inner}\n{html}</li>";
            }
            else
            {
                htmlBody.Add(html);
            }
        }

        public void EnterState(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            // List opening tags are handled within HandleListLogic due to nesting complexity.
        }

        public void ExitState(MarkdownConverter converter, List<string> htmlBody)
        {
            converter.CloseAllLists(htmlBody);
        }
    }
}
