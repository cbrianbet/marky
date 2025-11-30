using System.Text;

namespace Marky.Utils
{
    public class AttributeList
    {
        public string? Id { get; set; }
        public List<string> Classes { get; } = new();
        public Dictionary<string, string> Attributes { get; } = new();

        public bool IsEmpty => Id == null && Classes.Count == 0 && Attributes.Count == 0;

        public string ToHtmlAttributes()
        {
            var parts = new List<string>();

            if (!string.IsNullOrEmpty(Id))
                parts.Add($"id=\"{HtmlEncoder.EncodeAttribute(Id)}\"");

            if (Classes.Count > 0)
                parts.Add($"class=\"{HtmlEncoder.EncodeAttribute(string.Join(" ", Classes))}\"");

            foreach (var kv in Attributes)
            {
                if (kv.Value == null)
                    parts.Add(HtmlEncoder.EncodeAttribute(kv.Key));
                else
                    parts.Add($"{HtmlEncoder.EncodeAttribute(kv.Key)}=\"{HtmlEncoder.EncodeAttribute(kv.Value)}\"");
            }

            // Join with single spaces; no leading/trailing space so callers can prepend a space if they want.
            return string.Join(" ", parts);
        }
    }
}
