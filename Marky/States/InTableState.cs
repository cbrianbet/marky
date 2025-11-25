using System.Collections.Generic;
using System.Linq;
using Marky.Rules;

namespace Marky.States
{
    internal class InTableState : IState
    {
        private enum TableParseStep { Header, Separator, Body }
        private TableParseStep _step = TableParseStep.Header;
        private List<TableColumnAlignment> _alignments = new();
        private string[] _headerCells = System.Array.Empty<string>();
        private string _accumulatedRow = string.Empty;
        private bool _isAccumulatingRow = false;
        
        // Track active rowspans: each entry represents remaining rows for a column
        private List<int> _activeRowspans = new();
        private int _expectedColumnCount = 0;

        public void ProcessLine(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            if (_step == TableParseStep.Separator)
            {
                // This is the separator line. Parse alignments and render the header.
                _alignments = TableRule.ParseAlignments(line);
                
                htmlBody.Add("<table>");
                htmlBody.Add("  <thead>");
                htmlBody.Add("    <tr>");
                for (int i = 0; i < _headerCells.Length; i++)
                {
                    var cellContent = converter.ApplyInlineRulesToContent(_headerCells[i]);
                    var alignment = i < _alignments.Count ? _alignments[i] : TableColumnAlignment.None;
                    htmlBody.Add(GetTh(cellContent, alignment));
                }
                htmlBody.Add("    </tr>");
                htmlBody.Add("  </thead>");
                htmlBody.Add("  <tbody>");
                
                _step = TableParseStep.Body; // Move to the next step
                return;
            }

            // Handle multi-line cell continuation
            if (_isAccumulatingRow)
            {
                // We're continuing a previous row
                if (TableRule.HasLineContinuation(line))
                {
                    // Line continues to next line
                    _accumulatedRow += "\n" + TableRule.RemoveTrailingContinuation(line);
                    return;
                }
                else
                {
                    // This is the final continuation line
                    _accumulatedRow += "\n" + line;
                    var completedRow = _accumulatedRow;
                    _accumulatedRow = string.Empty;
                    _isAccumulatingRow = false;
                    
                    // Process the completed row
                    ProcessTableRow(converter, completedRow, htmlBody);
                    return;
                }
            }

            // From here, we are processing body rows.
            if (!TableRule.IsTableLine(line))
            {
                converter.TransitionToState(BlockState.None, line, htmlBody);
                converter.ProcessLine(line, htmlBody);
                return;
            }

            // Check if this table row has line continuation
            if (TableRule.HasLineContinuation(line))
            {
                _isAccumulatingRow = true;
                _accumulatedRow = TableRule.RemoveTrailingContinuation(line);
                return;
            }

            // Process single-line table row
            ProcessTableRow(converter, line, htmlBody);
        }

        private void ProcessTableRow(MarkdownConverter converter, string row, List<string> htmlBody)
        {
            var cells = TableRule.ParseRowCells(row);
            htmlBody.Add("  <tr>");
            
            int columnIndex = 0;
            int cellIndex = 0;
            
            // Ensure activeRowspans list is large enough
            while (_activeRowspans.Count < _expectedColumnCount)
            {
                _activeRowspans.Add(0);
            }
            
            while (columnIndex < _expectedColumnCount)
            {
                // Skip columns that are covered by active rowspans
                if (columnIndex < _activeRowspans.Count && _activeRowspans[columnIndex] > 0)
                {
                    _activeRowspans[columnIndex]--;
                    columnIndex++;
                    // If we have cells left and the current cell is empty, skip it as it's a placeholder for the rowspan
                    if (cellIndex < cells.Length && string.IsNullOrWhiteSpace(cells[cellIndex]))
                    {
                        cellIndex++;
                    }
                    continue;
                }
                
                // If we've run out of cells, break
                if (cellIndex >= cells.Length)
                {
                    break;
                }
                
                // Parse the cell for span information
                var (content, rowspan, colspan) = TableRule.ParseCellSpan(cells[cellIndex]);
                
                // If cell is empty and has no spans, it might be a placeholder
                // Skip it if there's actual content after it in the cells array
                if (string.IsNullOrWhiteSpace(content) && rowspan == 0 && colspan == 0)
                {
                    // Check if there are more cells with actual content after this one
                    bool hasContentAfter = false;
                    for (int i = cellIndex + 1; i < cells.Length; i++)
                    {
                        var (nextContent, _, _) = TableRule.ParseCellSpan(cells[i]);
                        if (!string.IsNullOrWhiteSpace(nextContent))
                        {
                            hasContentAfter = true;
                            break;
                        }
                    }
                    
                    // If there's content after, this empty cell is a placeholder - skip it
                    // Don't advance columnIndex as this placeholder doesn't correspond to a real column
                    if (hasContentAfter)
                    {
                        cellIndex++;
                        continue;
                    }
                }
                
                // Validate spans
                if (rowspan > 0)
                {
                    // Validate rowspan doesn't exceed reasonable bounds
                    if (rowspan > 100) rowspan = 100; // Cap at reasonable limit
                }
                
                if (colspan > 0)
                {
                    // Validate colspan doesn't exceed remaining columns
                    int remainingColumns = _expectedColumnCount - columnIndex;
                    if (colspan >= remainingColumns)
                    {
                        colspan = remainingColumns - 1; // Adjust to fit
                    }
                }
                
                // Process cell content with inline rules
                var cellContent = converter.ApplyInlineRulesToContent(content);
                var alignment = columnIndex < _alignments.Count ? _alignments[columnIndex] : TableColumnAlignment.None;
                
                // Generate HTML with span attributes
                htmlBody.Add(GetTd(cellContent, alignment, rowspan, colspan));
                
                // Track rowspan for future rows
                if (rowspan > 0)
                {
                    // Mark all columns covered by this cell (including colspan) for rowspan
                    int columnsToSpan = 1 + colspan;
                    for (int c = 0; c < columnsToSpan; c++)
                    {
                        int col = columnIndex + c;
                        if (col >= 0 && col < _activeRowspans.Count && col < _expectedColumnCount)
                        {
                            _activeRowspans[col] = rowspan;
                        }
                    }
                }
                else if (colspan > 0)
                {
                    // If no rowspan but has colspan, mark the additional columns as not having rowspan
                    for (int c = 1; c <= colspan; c++)
                    {
                        int col = columnIndex + c;
                        if (col >= 0 && col < _activeRowspans.Count && col < _expectedColumnCount)
                        {
                            // Ensure these columns are marked as 0 (no active rowspan from this cell)
                            // They might have rowspan from previous cells, so don't overwrite if > 0
                            if (_activeRowspans[col] == 0)
                            {
                                _activeRowspans[col] = 0; // Already 0, but explicit
                            }
                        }
                    }
                }
                
                // Advance column index (1 for base column + colspan for additional columns)
                columnIndex += 1 + colspan;
                cellIndex++;
            }
            
            // Fill any remaining columns only if we haven't processed all cells
            // If we've processed all cells, remaining columns are likely covered by rowspan/colspan
            if (cellIndex >= cells.Length)
            {
                // We've processed all cells, so remaining columns are covered by spans - don't fill them
                // Just skip any remaining rowspan columns
                while (columnIndex < _expectedColumnCount && columnIndex < _activeRowspans.Count && _activeRowspans[columnIndex] > 0)
                {
                    _activeRowspans[columnIndex]--;
                    columnIndex++;
                }
            }
            else
            {
                // Fill any remaining columns (shouldn't happen in valid tables, but handle gracefully)
                while (columnIndex < _expectedColumnCount)
                {
                    if (_activeRowspans[columnIndex] > 0)
                    {
                        _activeRowspans[columnIndex]--;
                        columnIndex++;
                    }
                    else
                    {
                        // Empty cell for missing column
                        var alignment = columnIndex < _alignments.Count ? _alignments[columnIndex] : TableColumnAlignment.None;
                        htmlBody.Add(GetTd(string.Empty, alignment, 0, 0));
                        columnIndex++;
                    }
                }
            }
            
            htmlBody.Add("  </tr>");
        }

        public void EnterState(MarkdownConverter converter, string line, List<string> htmlBody)
        {
            // line is the header line. Store it and prepare to process the separator.
            _headerCells = TableRule.ParseRowCells(line);
            _expectedColumnCount = _headerCells.Length;
            _activeRowspans.Clear();
            _step = TableParseStep.Separator;
        }

        public void ExitState(MarkdownConverter converter, List<string> htmlBody)
        {
            // Handle any pending accumulated row
            if (_isAccumulatingRow && !string.IsNullOrEmpty(_accumulatedRow))
            {
                ProcessTableRow(converter, _accumulatedRow, htmlBody);
                _accumulatedRow = string.Empty;
                _isAccumulatingRow = false;
            }
            
            htmlBody.Add("  </tbody>");
            htmlBody.Add("</table>");
        }

        private string GetAlignmentAttribute(TableColumnAlignment alignment)
        {
            return alignment switch
            {
                TableColumnAlignment.Left => " style=\"text-align: left;\"",
                TableColumnAlignment.Center => " style=\"text-align: center;\"",
                TableColumnAlignment.Right => " style=\"text-align: right;\"",
                _ => ""
            };
        }

        private string GetTh(string content, TableColumnAlignment alignment)
        {
            return $"      <th{GetAlignmentAttribute(alignment)}>{content}</th>";
        }

        private string GetTd(string content, TableColumnAlignment alignment, int rowspan = 0, int colspan = 0)
        {
            var attrParts = new List<string>();
            
            // Add alignment style if present
            var alignmentAttr = GetAlignmentAttribute(alignment);
            if (!string.IsNullOrEmpty(alignmentAttr))
            {
                attrParts.Add(alignmentAttr.Trim());
            }
            
            // Add rowspan if present
            if (rowspan > 0)
            {
                attrParts.Add($"rowspan=\"{rowspan + 1}\""); // +1 because rowspan includes the current row
            }
            
            // Add colspan if present
            if (colspan > 0)
            {
                attrParts.Add($"colspan=\"{colspan + 1}\""); // +1 because colspan includes the current column
            }
            
            string attrString = attrParts.Count > 0 ? " " + string.Join(" ", attrParts) : "";
            
            return $"      <td{attrString}>{content}</td>";
        }
    }
}
