using System.Text.RegularExpressions;

namespace Marky.Rules
{
    /// <summary>
    /// A rule to convert Markdown strikethrough text (~~text~~) into HTML s tags.
    /// </summary>
    public class StrikethroughRule : IParseRule
    {
        public string Apply(string markdown)
        {
            return Regex.Replace(markdown, @"~~(.*?)~~", "<s>$1</s>");
        }
    }
}
