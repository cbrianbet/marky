using System.Net;

namespace Marky.Rules
{
    public static class DefinitionListRule
    {
        public static List<string?> ProcessDefinitionLists(List<string?> rawLines)
        {
            var n = rawLines.Count;
            var result = new List<string?>(new string[n]);
            for (var idx = 0; idx < n; idx++)
                result[idx] = rawLines[idx]?.TrimEnd('\r');

            int i = 0;
            while (i < n)
            {
                var curr = rawLines[i];
                if (string.IsNullOrWhiteSpace(curr))
                {
                    i++;
                    continue;
                }

                int nextNonEmpty = i + 1;
                while (nextNonEmpty < n && string.IsNullOrWhiteSpace(rawLines[nextNonEmpty]))
                    nextNonEmpty++;

                bool nextIsDef = false;
                if (nextNonEmpty < n)
                {
                    var peek = rawLines[nextNonEmpty] ?? string.Empty;
                    nextIsDef = peek.TrimStart().StartsWith(":");
                }

                if (!nextIsDef)
                {
                    i++;
                    continue;
                }

                var dlParts = new List<string>();
                int writeStart = i;
                int consumeUntil = i;

                while (true)
                {
                    if (i >= n) break;

                    var term = (rawLines[i] ?? string.Empty).Trim();
                    dlParts.Add($"<dt>{WebUtility.HtmlEncode(term)}</dt>");

                    int defIndex = i + 1;
                    while (defIndex < n && string.IsNullOrWhiteSpace(rawLines[defIndex]))
                        defIndex++;

                    if (defIndex >= n || !(rawLines[defIndex]?.TrimStart().StartsWith(":") ?? false))
                    {
                        consumeUntil = defIndex;
                        break;
                    }

                    while (defIndex < n)
                    {
                        var cand = rawLines[defIndex] ?? string.Empty;
                        if (string.IsNullOrWhiteSpace(cand))
                            break;
                        var cs = cand.TrimStart();
                        if (!cs.StartsWith(":"))
                            break;
                        var defText = cs.Length > 1 ? cs.Substring(1).TrimStart() : string.Empty;
                        dlParts.Add($"<dd>{WebUtility.HtmlEncode(defText)}</dd>");
                        defIndex++;
                    }

                    consumeUntil = defIndex;

                    if (consumeUntil >= n)
                    {
                        break;
                    }

                    int nextCandidate = consumeUntil;
                    while (nextCandidate < n && string.IsNullOrWhiteSpace(rawLines[nextCandidate]))
                        nextCandidate++;

                    if (nextCandidate >= n)
                    {
                        i = consumeUntil;
                        break;
                    }

                    int afterNext = nextCandidate + 1;
                    while (afterNext < n && string.IsNullOrWhiteSpace(rawLines[afterNext]))
                        afterNext++;

                    if (afterNext < n && (rawLines[afterNext]?.TrimStart().StartsWith(":") ?? false))
                    {
                        i = nextCandidate;
                        continue;
                    }

                    i = consumeUntil;
                    break;
                } 

                result[writeStart] = $"<dl>{string.Join("", dlParts)}</dl>";

                for (int k = writeStart + 1; k < consumeUntil && k < n; k++)
                    result[k] = string.Empty;

                i = Math.Max(consumeUntil, writeStart + 1);
            }

            return result;
        }
    }
}
