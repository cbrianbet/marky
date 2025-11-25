using System.Text.RegularExpressions;

namespace Marky.Utils;

public static class WordCounter
{
    // Matches typical word characters. Good balance between accuracy + speed.
    private static readonly Regex WordRegex = new Regex(@"\b\w+\b", RegexOptions.Compiled);

    public static int CountWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        return WordRegex.Matches(text).Count;
    }
}
