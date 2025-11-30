using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Marky.Utils
{
    public static class AttributeListPreprocessor
    {
        // A line that is only an attribute list: {#id .class key=val}
        private static readonly Regex AttributeLineRegex =
            new(@"^\s*\{.*\}\s*$", RegexOptions.Compiled);

        // Fenced code markers: ``` or ~~~ at start of line (trimmed)
        private static readonly Regex FenceRegex =
            new(@"^(```|~~~)", RegexOptions.Compiled);

        /// <summary>
        /// Scans lines for attribute-only lines like `{.note}` and moves them up
        /// to the previous non-empty line as same-line attributes:
        ///
        /// Text paragraph
        /// {.note}
        ///
        /// => Text paragraph {.note}
        ///
        /// Skips lines inside fenced code blocks.
        /// </summary>
        public static List<string> ProcessLines(List<string> lines)
        {
            if (lines.Count == 0)
                return lines;

            bool inFence = false;

            for (int i = 0; i < lines.Count; i++)
            {
                var trimmed = lines[i].Trim();

                // Track entering/exiting fenced code blocks
                if (FenceRegex.IsMatch(trimmed))
                {
                    inFence = !inFence;
                    continue;
                }

                // Only consider attribute-only lines outside fenced code
                if (!AttributeLineRegex.IsMatch(trimmed) || inFence)
                    continue;

                // Find previous non-empty line to attach to
                var prev = i - 1;
                while (prev >= 0 && string.IsNullOrWhiteSpace(lines[prev]))
                    prev--;

                if (prev < 0)
                    continue; // nothing to attach to

                // Append attribute list to the previous line
                // e.g. "Text paragraph" + " {.note}" => "Text paragraph {.note}"
                lines[prev] = lines[prev].TrimEnd() + " " + trimmed;

                // Remove the attribute-only line (keep as empty to preserve indexes)
                lines[i] = string.Empty;
            }

            return lines;
        }
    }
}
