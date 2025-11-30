using System.Text.RegularExpressions;

namespace Marky.Utils
{
    public static class AttributeParser
    {
        private static readonly Regex AttrListRegex = new Regex(@"^\{\s*(.*?)\s*\}$", RegexOptions.Compiled | RegexOptions.Singleline);

        // tokenization: id (#...), class (.class), key=value, key="value", key='value', bare-attr
        private static readonly Regex TokenRegex = new Regex(
            @"(?:(?:#(?<id>[-A-Za-z0-9_:]+))|(?:\.(?<class>[-A-Za-z0-9_:.]+))|(?:(?<key>[-A-Za-z0-9_:]+)\s*=\s*(?:""(?<dq>[^""]*)""|'(?<sq>[^']*)'|(?<unq>[^ \t""']+)))|(?<bare>[-A-Za-z0-9_:]+))",
            RegexOptions.Compiled);

        public static AttributeList Parse(string input)
        {
            var result = new AttributeList();

            if (string.IsNullOrWhiteSpace(input))
                return result;

            // Extract contents if the caller included braces
            var m = AttrListRegex.Match(input.Trim());
            string inner = m.Success ? m.Groups[1].Value : input.Trim();

            // Tokenize
            foreach (Match tok in TokenRegex.Matches(inner))
            {
                if (tok.Groups["id"].Success)
                {
                    result.Id = SanitizeId(tok.Groups["id"].Value);
                }
                else if (tok.Groups["class"].Success)
                {
                    result.Classes.Add(SanitizeClass(tok.Groups["class"].Value));
                }
                else if (tok.Groups["key"].Success)
                {
                    var key = tok.Groups["key"].Value;
                    var val = tok.Groups["dq"].Success ? tok.Groups["dq"].Value
                              : tok.Groups["sq"].Success ? tok.Groups["sq"].Value
                              : tok.Groups["unq"].Success ? tok.Groups["unq"].Value
                              : string.Empty;

                    result.Attributes[SanitizeAttributeName(key)] = val;
                }
                else if (tok.Groups["bare"].Success)
                {
                    // boolean attribute
                    var key = tok.Groups["bare"].Value;
                    result.Attributes[SanitizeAttributeName(key)] = null!;
                }
            }

            return result;
        }

        // Sanitizers: keep simple rules — remove quotes, illegal whitespace, etc.
        private static string SanitizeId(string id)
        {
            if (string.IsNullOrEmpty(id)) return id;
            // allow letters, digits, hyphen, underscore, colon, period
            return Regex.Replace(id, @"[^\w\-\:\.]", "-");
        }

        private static string SanitizeClass(string cls)
        {
            if (string.IsNullOrEmpty(cls)) return cls;
            return Regex.Replace(cls, @"[^\w\-\:\.]", "-");
        }

        private static string SanitizeAttributeName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            return Regex.Replace(name, @"[^\w\-\:\.]", "");
        }
    }
}