using Marky.Rules;

namespace Marky.States
{
    /// <summary>
    /// Handles the processing of blockquote content, including support for nested blockquotes.
    /// Blockquotes are accumulated in a buffer and processed when the state exits or when
    /// transitioning to a different state.
    /// </summary>
    internal class InBlockquoteState : IState
    {
        private int _baseNestingLevel = 1;
        private readonly List<string> _contentBuffer = new();

        public void ProcessLine(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            // Check if this line is still part of the blockquote
            // A line without > marker ends the blockquote
            if (!BlockquoteRule.IsBlockquote(line))
            {
                ProcessAccumulatedContent(converter, htmlBody);
                converter.TransitionToState(BlockState.None, line, htmlBody);
                converter.ProcessLine(line, htmlBody);
                return;
            }

            // Add line to buffer for later processing
            _contentBuffer.Add(line);
        }

        public void EnterState(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            htmlBody.Add("<blockquote>");
            _baseNestingLevel = BlockquoteRule.GetNestingLevel(line);
            _contentBuffer.Clear();
        }

        public void ExitState(MarkdownConverter converter, List<string> htmlBody)
        {
            ProcessAccumulatedContent(converter, htmlBody);
            htmlBody.Add("</blockquote>");
        }

        /// <summary>
        /// Processes the accumulated blockquote lines, handling nested blockquotes recursively.
        /// Each line is examined to determine if it belongs to the current level or a nested level.
        /// </summary>
        private void ProcessAccumulatedContent(MarkdownConverter converter, List<string> htmlBody)
        {
            if (_contentBuffer.Count == 0)
                return;

            var i = 0;
            while (i < _contentBuffer.Count)
            {
                var line = _contentBuffer[i];
                
                if (string.IsNullOrWhiteSpace(line))
                {
                    i++;
                    continue;
                }

                var currentLevel = BlockquoteRule.GetNestingLevel(line);

                if (currentLevel > _baseNestingLevel)
                {
                    i = ProcessNestedBlockquote(converter, htmlBody, i, currentLevel);
                }
                else
                {
                    i = ProcessParagraph(converter, htmlBody, i);
                }
            }
            
            _contentBuffer.Clear();
        }

        /// <summary>
        /// Processes a nested blockquote starting at the given index.
        /// Collects consecutive lines that belong to the nested level, strips one level of markers,
        /// and recursively converts them using a new converter instance.
        /// </summary>
        /// <returns>The next index to process.</returns>
        private int ProcessNestedBlockquote(MarkdownConverter converter, List<string> htmlBody, int startIndex, int nestedLevel)
        {
            var nestedLines = new List<string>();
            var i = startIndex;

            while (i < _contentBuffer.Count)
            {
                var line = _contentBuffer[i];
                
                if (string.IsNullOrWhiteSpace(line))
                {
                    // Look ahead to determine if blank line is within nested blockquote
                    if (HasMoreNestedLines(i, nestedLevel))
                    {
                        nestedLines.Add(string.Empty);
                        i++;
                        continue;
                    }
                    break;
                }

                var currentLevel = BlockquoteRule.GetNestingLevel(line);
                if (currentLevel <= _baseNestingLevel)
                {
                    break;
                }

                nestedLines.Add(BlockquoteRule.StripOneLevel(line));
                i++;
            }

            if (nestedLines.Count > 0)
            {
                var nestedMarkdown = string.Join("\n", nestedLines);
                var nestedConverter = CreateNestedConverter(converter);
                var nestedHtml = nestedConverter.Convert(nestedMarkdown);
                htmlBody.Add(nestedHtml);
            }

            return i;
        }

        /// <summary>
        /// Checks if there are more lines at or above the specified nesting level after the given index.
        /// </summary>
        private bool HasMoreNestedLines(int currentIndex, int minLevel)
        {
            for (int j = currentIndex + 1; j < _contentBuffer.Count; j++)
            {
                if (!string.IsNullOrWhiteSpace(_contentBuffer[j]))
                {
                    return BlockquoteRule.GetNestingLevel(_contentBuffer[j]) >= minLevel;
                }
            }
            return false;
        }

        /// <summary>
        /// Creates a new converter instance for processing nested content,
        /// copying footnotes and abbreviations from the parent converter.
        /// </summary>
        private MarkdownConverter CreateNestedConverter(MarkdownConverter parent)
        {
            var nested = new MarkdownConverter();
            
            foreach (var kvp in parent.Footnotes)
                nested.Footnotes[kvp.Key] = kvp.Value;
                
            foreach (var kvp in parent.Abbreviations)
                nested.Abbreviations[kvp.Key] = kvp.Value;
                
            return nested;
        }

        /// <summary>
        /// Processes a single line at the current blockquote level as a paragraph.
        /// </summary>
        /// <returns>The next index to process.</returns>
        private int ProcessParagraph(MarkdownConverter converter, List<string> htmlBody, int startIndex)
        {
            var line = _contentBuffer[startIndex];
            
            if (string.IsNullOrWhiteSpace(line))
                return startIndex + 1;

            var currentLevel = BlockquoteRule.GetNestingLevel(line);
            if (currentLevel != _baseNestingLevel)
                return startIndex + 1;

            var content = BlockquoteRule.StripLevels(line, _baseNestingLevel);
            if (!string.IsNullOrWhiteSpace(content))
            {
                var processedContent = converter.ApplyInlineRulesToContent(content);
                htmlBody.Add($"<p>{processedContent}</p>");
            }

            return startIndex + 1;
        }
    }
}
