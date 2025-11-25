using System.Text;

namespace Marky.Rules;

public class SpoilerRule : IParseRule
{
    public string Apply(string markdown)
    {
        var result = new StringBuilder();
        int i = 0;
        var spoilerContent = new StringBuilder();
        bool inSpoiler = false;

        while (i < markdown.Length)
        {
            // Check if we found spoiler markers "||"
            if (i + 1 < markdown.Length && markdown[i] == '|' && markdown[i + 1] == '|')
            {
                if (inSpoiler)
                {
                    // Closing spoiler - add the spoiler content as a span
                    result.Append($"<span class=\"spoiler\">{spoilerContent}</span>");
                    spoilerContent.Clear();
                    inSpoiler = false;
                    i += 2; // Skip both pipes
                }
                else
                {
                    // Opening spoiler
                    inSpoiler = true;
                    i += 2; // Skip both pipes
                    
                    // If this is immediately followed by another ||, it's an empty spoiler
                    if (i < markdown.Length - 1 && markdown[i] == '|' && markdown[i + 1] == '|')
                    {
                        result.Append($"<span class=\"spoiler\"></span>");
                        spoilerContent.Clear();
                        inSpoiler = false;
                        i += 2; // Skip the next pair too
                    }
                }
            }
            else if (inSpoiler)
            {
                // Inside spoiler - accumulate content
                spoilerContent.Append(markdown[i]);
                i++;
            }
            else
            {
                // Outside spoiler - copy character as-is
                result.Append(markdown[i]);
                i++;
            }
        }

        // Handle case where spoiler wasn't closed properly
        if (inSpoiler)
        {
            result.Append("||").Append(spoilerContent);
        }

        return result.ToString();
    }
}