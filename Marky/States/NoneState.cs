using System.Collections.Generic;
using Marky.Rules;
using Marky.Utils;

namespace Marky.States
{
    internal class NoneState : IState
    {
        public void ProcessLine(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                converter.FlushParagraphBuffer(htmlBody);
                return;
            }

            // Look ahead to see if this line and the next form a Setext header.
            var nextLine = converter.PeekNextLine();
            if (nextLine != null && !string.IsNullOrWhiteSpace(line))
            {
                var isH1 = SetextHeaderRule.IsH1(nextLine);
                var isH2 = SetextHeaderRule.IsH2(nextLine);

                if (isH1 || isH2)
                {
                    converter.FlushParagraphBuffer(htmlBody);
                    var level = isH1 ? 1 : 2;
                    var cleanContent = HeaderRule.StripInlineMarkdown(line);
                    
                    string id;
                    string anchorLink = string.Empty;
                    
                    if (converter.AutoGenerateHeaderIds)
                    {
                        // Generate slug using SlugGenerator
                        var baseSlug = SlugGenerator.Generate(cleanContent);
                        
                        // Ensure uniqueness by tracking used IDs
                        id = SlugGenerator.GenerateUnique(baseSlug, converter.UsedHeaderIds);
                        converter.UsedHeaderIds.Add(id);
                        
                        // Add anchor link HTML
                        anchorLink = $" <a href=\"#{id}\" class=\"header-anchor\" aria-label=\"Anchor\">#</a>";
                    }
                    else
                    {
                        // Fallback to old behavior if auto-IDs are disabled
                        id = HeaderRule.GenerateId(cleanContent);
                    }
                    
                    converter.Headers.Add(new Header { Level = level, Text = cleanContent, Id = id });
                    var content = converter.ApplyInlineRulesToContent(line);
                    htmlBody.Add($"<h{level} id=\"{id}\">{content}{anchorLink}</h{level}>");
                    converter.AdvanceLine(); // Consume the underline
                    return;
                }
            }

            // Look ahead to see if this line and the next form a table.
            if (TableRule.IsTableLine(line) && nextLine != null && TableRule.IsSeparatorLine(nextLine))
            {
                converter.FlushParagraphBuffer(htmlBody); // Close any open paragraphs before starting a table
                converter.TransitionToState(BlockState.InTable, line, htmlBody);
                return;
            }

            var targetState = converter.GetStateForLine(line);

            if (targetState != BlockState.None)
            {
                converter.TransitionToState(targetState, line, htmlBody);
                if (targetState != BlockState.InFencedCodeBlock)
                {
                    converter.ProcessLine(line, htmlBody);
                }
                return;
            }
            
            converter.HandleDefaultLogic(line, htmlBody);
        }

        public void EnterState(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            // No special action on entering None state.
        }

        public void ExitState(MarkdownConverter converter, List<string> htmlBody)
        {
            if (!string.IsNullOrEmpty(converter.PotentialTableHeader))
            {
                converter.HandleDefaultLogic(converter.PotentialTableHeader, htmlBody);
                converter.PotentialTableHeader = string.Empty;
            }
            converter.FlushParagraphBuffer(htmlBody);
        }
    }
}
