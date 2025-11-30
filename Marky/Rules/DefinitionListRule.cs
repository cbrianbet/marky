using System.Net;

namespace Marky.Rules
{
    public static class DefinitionListRule
    {
        public static List<string?> ProcessDefinitionLists(List<string?> rawLines)
        {
            if (rawLines == null) throw new ArgumentNullException(nameof(rawLines));

            int n = rawLines.Count;
            var result = new List<string?>(new string[n]);

            // normalize CR and copy initial content so we can reference rawLines safely
            for (int idx = 0; idx < n; idx++)
                result[idx] = rawLines[idx] == null ? null : rawLines[idx]!.TrimEnd('\r');

            // helper: find next non-empty index starting at start (inclusive)
            int NextNonEmpty(int start)
            {
                int p = start;
                while (p < n && string.IsNullOrWhiteSpace(rawLines[p])) p++;
                return p;
            }

            // helper: returns true if the line at index 'termIndex' is followed (after optional blanks)
            // by a definition line (a line whose TrimStart() starts with ':').
            bool TermHasDefinitionAfter(int termIndex)
            {
                int after = termIndex + 1;
                after = NextNonEmpty(after);
                if (after >= n) return false;
                var s = rawLines[after] ?? string.Empty;
                return s.TrimStart().StartsWith(":");
            }

            int i = 0;
            while (i < n)
            {
                var cur = rawLines[i];
                if (string.IsNullOrWhiteSpace(cur))
                {
                    i++;
                    continue;
                }

                // Find next non-empty line after i
                int nextNonEmpty = NextNonEmpty(i + 1);
                if (nextNonEmpty >= n)
                {
                    i++;
                    continue;
                }

                // If the next non-empty line is not a definition, this isn't a term for a definition list.
                if (!((rawLines[nextNonEmpty] ?? string.Empty).TrimStart().StartsWith(":")))
                {
                    i++;
                    continue;
                }

                // We appear to have a definition-list starting at or after i.
                int writeStart = i; // where we'll put the <dl> in result
                var dlParts = new List<string>();

                int cursor = i;
                while (cursor < n)
                {
                    // Move cursor to next non-empty (term candidate)
                    cursor = NextNonEmpty(cursor);
                    if (cursor >= n) break;

                    // If we find a definition line when expecting a term, stop collecting
                    if ((rawLines[cursor] ?? string.Empty).TrimStart().StartsWith(":"))
                        break;

                    // This line is a term candidate. Check it has a following definition
                    if (!TermHasDefinitionAfter(cursor))
                    {
                        // If this is the first thing we tried to collect, abort the whole dl collection
                        if (dlParts.Count == 0)
                        {
                            dlParts.Clear();
                        }
                        break;
                    }

                    // Add the <dt>
                    var term = (rawLines[cursor] ?? string.Empty).Trim();
                    dlParts.Add($"<dt>{WebUtility.HtmlEncode(term)}</dt>");

                    // Collect consecutive definition lines after this term
                    int defIndex = NextNonEmpty(cursor + 1);
                    while (defIndex < n)
                    {
                        var cand = rawLines[defIndex];
                        if (string.IsNullOrWhiteSpace(cand))
                            break;
                        var cs = cand!.TrimStart();
                        if (!cs.StartsWith(":"))
                            break;
                        var defText = cs.Length > 1 ? cs.Substring(1).TrimStart() : string.Empty;
                        
                        if (defText.StartsWith(">"))
                        {
                            // strip leading ">" and optional space
                            var inner = defText.Substring(1);
                            if (inner.StartsWith(" "))
                                inner = inner.Substring(1);

                            dlParts.Add(
                                $"<dd><blockquote>{WebUtility.HtmlEncode(inner)}</blockquote></dd>");
                        }
                        else
                        {
                            dlParts.Add($"<dd>{WebUtility.HtmlEncode(defText)}</dd>");
                        }
                        
                        defIndex++;
                    }

                    // Move cursor after the last collected definition
                    cursor = defIndex;

                    // peek ahead: is there another term (possibly after blanks) that has a definition?
                    int nextTermCandidate = NextNonEmpty(cursor);
                    if (nextTermCandidate >= n) break;

                    if ((rawLines[nextTermCandidate] ?? string.Empty).TrimStart().StartsWith(":"))
                    {
                        // isolated ':' where term expected -> stop
                        break;
                    }

                    if (TermHasDefinitionAfter(nextTermCandidate))
                    {
                        // continue collecting with new term
                        cursor = nextTermCandidate;
                        continue;
                    }

                    // otherwise stop collection
                    break;
                }

                if (dlParts.Count == 0)
                {
                    i++;
                    continue;
                }

                // Determine last consumed index: scan forward from writeStart to include the terms and their definitions
                int lastConsumed = writeStart;
                int scan = writeStart;
                while (scan < n)
                {
                    // if blank: check if next non-empty is a definition or term-with-def; if so, include and continue
                    if (string.IsNullOrWhiteSpace(rawLines[scan]))
                    {
                        int look = NextNonEmpty(scan + 1);
                        if (look >= n) { lastConsumed = scan; break; }

                        if ((rawLines[look] ?? string.Empty).TrimStart().StartsWith(":") || TermHasDefinitionAfter(look))
                        {
                            lastConsumed = look;
                            scan = look + 1;
                            continue;
                        }
                        else break;
                    }

                    // definition line -> include
                    if ((rawLines[scan] ?? string.Empty).TrimStart().StartsWith(":"))
                    {
                        lastConsumed = scan;
                        scan++;
                        continue;
                    }

                    // term candidate: include if it has a following definition
                    if (TermHasDefinitionAfter(scan))
                    {
                        lastConsumed = scan;
                        scan++;
                        continue;
                    }

                    // otherwise stop
                    break;
                }

                // Emit the combined <dl> at the writeStart index
                result[writeStart] = $"<dl>{string.Join("", dlParts)}</dl>";

                // Clear consumed lines (after writeStart up to lastConsumed)
                for (int k = writeStart + 1; k <= lastConsumed && k < n; k++)
                    result[k] = string.Empty;

                // Advance i to the first unconsumed line
                i = Math.Max(lastConsumed + 1, writeStart + 1);
            }

            return result;
        }

    }
}
