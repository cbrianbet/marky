using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Marky.Utils
{
    /// <summary>
    /// Pre-processes markdown lines to attach standalone attribute blocks
    /// (e.g. "{.note #id}") to the preceding content line.
    ///
    /// Example:
    ///   "Paragraph text"
    ///   "{.note}"
    /// becomes:
    ///   "Paragraph text {.note}"
    ///   ""
    /// </summary>
    public static class AttributeBlockProcessor
    {
        // A line that is ONLY an attribute list: { ... }
        private static readonly Regex AttributeOnlyLineRegex =
            new(@"^\s*\{[^}]+\}\s*$", RegexOptions.Compiled);

        public static List<string?> MergeFollowingAttributeLines(IReadOnlyList<string?> lines)
        {
            var result = new List<string?>(lines);

            for (int i = 0; i < result.Count; i++)
            {
                var line = result[i];
                if (line is null) continue;

                var trimmed = line.Trim();
                if (!IsAttributeOnlyLine(trimmed))
                    continue;

                // Find previous non-empty, non-attribute-only line
                int prev = i - 1;
                while (prev >= 0 && string.IsNullOrWhiteSpace(result[prev]))
                    prev--;

                if (prev >= 0 && result[prev] != null && !IsAttributeOnlyLine(result[prev]!.Trim()))
                {
                    // Attach the attribute block to the end of the previous line
                    // Keep a space so rules see `... {#id .class}`
                    result[prev] = result[prev]!.TrimEnd() + " " + trimmed;

                    // Consume this attribute line so it doesn't become a paragraph
                    result[i] = string.Empty;
                }
                // If there is no valid previous line, just leave it as-is (or blank it if you prefer)
            }

            return result;
        }

        private static bool IsAttributeOnlyLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return false;
            return AttributeOnlyLineRegex.IsMatch(line);
        }
    }
}
