using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Marky.Rules
{
    public enum TableColumnAlignment
    {
        None,
        Left,
        Center,
        Right
    }

    public class TableRule : IParseRule
    {
        public string Apply(string markdown)
        {
            // This rule is used for detection and parsing by the state machine,
            // not for direct application on a single line.
            return markdown;
        }

        public static bool IsTableLine(string line)
        {
            return HasUnescapedPipes(line);
        }

        public static bool IsSeparatorLine(string line)
        {
            if (!IsTableLine(line)) return false;

            var columns = SplitTableRow(line);
            return columns.All(c => Regex.IsMatch(c.Trim(), @"^:?-+:?$"));
        }

        public static List<TableColumnAlignment> ParseAlignments(string separatorLine)
        {
            var columns = SplitTableRow(separatorLine);
            return columns.Select(c =>
            {
                var trimmed = c.Trim();
                bool startsWithColon = trimmed.StartsWith(":");
                bool endsWithColon = trimmed.EndsWith(":");

                if (startsWithColon && endsWithColon) return TableColumnAlignment.Center;
                if (startsWithColon) return TableColumnAlignment.Left;
                if (endsWithColon) return TableColumnAlignment.Right;
                return TableColumnAlignment.None;
            }).ToList();
        }

        public static string[] ParseRowCells(string line)
        {
            var cells = SplitTableRow(line);
            return cells.Select(c => UnescapePipes(c.Trim())).ToArray();
        }

        /// <summary>
        /// Parses a cell to detect rowspan (^^) and colspan (>) markers and returns the cleaned content and span information.
        /// </summary>
        public static (string content, int rowspan, int colspan) ParseCellSpan(string cellContent)
        {
            if (string.IsNullOrEmpty(cellContent))
            {
                return (string.Empty, 0, 0);
            }

            var trimmed = cellContent.TrimEnd();
            int rowspan = 0;
            int colspan = 0;

            // Find the last occurrence of > (colspan marker comes at the end)
            int lastGreaterThanIndex = trimmed.LastIndexOf('>');
            if (lastGreaterThanIndex >= 0)
            {
                // Count consecutive > markers from that position
                int greaterThanCount = 0;
                for (int i = lastGreaterThanIndex; i < trimmed.Length && trimmed[i] == '>'; i++)
                {
                    greaterThanCount++;
                }
                // Each > represents one additional column (colspan = count)
                colspan = greaterThanCount;
                // Remove > markers from the end
                trimmed = trimmed.Substring(0, lastGreaterThanIndex).TrimEnd();
            }

            // Find the last occurrence of ^^ (rowspan marker, may come before >)
            int lastCaretIndex = trimmed.LastIndexOf('^');
            if (lastCaretIndex >= 1 && trimmed[lastCaretIndex - 1] == '^')
            {
                // Found ^^, count consecutive ^ markers
                int caretCount = 0;
                for (int i = lastCaretIndex; i >= 0 && trimmed[i] == '^'; i--)
                {
                    caretCount++;
                }
                // Each pair of ^^ represents one additional row (rowspan = pairs)
                rowspan = caretCount / 2;
                // Remove ^^ markers
                int firstCaretIndex = lastCaretIndex - caretCount + 1;
                // Remove the ^^ part, but keep text before and after it
                string beforeCaret = trimmed.Substring(0, firstCaretIndex).TrimEnd();
                string afterCaret = trimmed.Substring(lastCaretIndex + 1).TrimStart();
                trimmed = (beforeCaret + " " + afterCaret).Trim();
            }

            return (trimmed, rowspan, colspan);
        }

        public static bool HasLineContinuation(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;
            
            var trimmed = line.TrimEnd();
            if (trimmed.Length == 0) return false;
            
            // Check if line ends with backslash
            if (trimmed[trimmed.Length - 1] != '\\') return false;
            
            // Count consecutive backslashes from the end
            int backslashCount = 0;
            for (int i = trimmed.Length - 1; i >= 0 && trimmed[i] == '\\'; i--)
            {
                backslashCount++;
            }
            
            // Odd number of backslashes means the last one is not escaped
            return backslashCount % 2 == 1;
        }

        public static string RemoveTrailingContinuation(string line)
        {
            var trimmed = line.TrimEnd();
            if (trimmed.Length == 0) return line;
            
            // Remove the trailing backslash if present
            if (HasLineContinuation(line))
            {
                return trimmed.Substring(0, trimmed.Length - 1);
            }
            
            return line;
        }

        private static string[] SplitTableRow(string line)
        {
            var cells = new List<string>();
            var currentCell = new StringBuilder();
            var trimmedLine = line.Trim();
            
            for (int i = 0; i < trimmedLine.Length; i++)
            {
                char current = trimmedLine[i];
                
                if (current == '\\' && i + 1 < trimmedLine.Length)
                {
                    char next = trimmedLine[i + 1];
                    currentCell.Append(current);
                    currentCell.Append(next);
                    i++;
                }
                else if (current == '|')
                {
                    var cellContent = currentCell.ToString();
                    
                    if (i > 0 && i < trimmedLine.Length - 1)
                    {
                        cells.Add(cellContent);
                        currentCell.Clear();
                    }
                    else if (i == 0 || i == trimmedLine.Length - 1)
                    {
                        if (cellContent.Length > 0)
                        {
                            cells.Add(cellContent);
                            currentCell.Clear();
                        }
                    }
                }
                else
                {
                    currentCell.Append(current);
                }
            }
            
            if (currentCell.Length > 0)
            {
                cells.Add(currentCell.ToString());
            }
            
            return cells.ToArray();
        }

        private static string UnescapePipes(string text)
        {
            return text.Replace(@"\|", "|");
        }

        private static bool HasUnescapedPipes(string line)
        {
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == '|')
                {
                    if (i > 0 && line[i - 1] == '\\')
                    {
                        int backslashCount = 0;
                        int j = i - 1;
                        while (j >= 0 && line[j] == '\\')
                        {
                            backslashCount++;
                            j--;
                        }
                        if (backslashCount % 2 == 0)
                        {
                            return true;
                        }
                    }
                    else
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
