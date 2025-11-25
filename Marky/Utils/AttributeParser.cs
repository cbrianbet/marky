using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Marky.Utils
{
    public static class AttributeParser
    {
        public static string Parse(string attributeString)
        {
            if (string.IsNullOrWhiteSpace(attributeString))
            {
                return string.Empty;
            }

            var attributes = new StringBuilder();
            var remaining = new StringBuilder(attributeString);

            // ID
            var idRegex = new Regex(@"#([\w-]+)");
            var idMatch = idRegex.Match(remaining.ToString());
            if (idMatch.Success)
            {
                attributes.Append($" id=\"{idMatch.Groups[1].Value}\"");
                remaining.Replace(idMatch.Value, "");
            }

            // Classes
            var classRegex = new Regex(@"\.([\w-]+)");
            var classes = new List<string>();
            var classMatches = classRegex.Matches(remaining.ToString());
            foreach (Match match in classMatches)
            {
                classes.Add(match.Groups[1].Value);
                remaining.Replace(match.Value, "");
            }
            if (classes.Count > 0)
            {
                attributes.Append($" class=\"{string.Join(" ", classes)}\"");
            }

            // Key-Value Pairs
            var parts = remaining.ToString().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                var eqIndex = part.IndexOf('=');
                if (eqIndex > 0)
                {
                    var key = part.Substring(0, eqIndex);
                    var value = part.Substring(eqIndex + 1).Trim('"', '\'');
                    attributes.Append($" {key}=\"{value}\"");
                }
            }

            return attributes.ToString().Trim();
        }
    }
}