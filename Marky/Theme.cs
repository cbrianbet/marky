using System.Text.Json.Serialization;

namespace Marky;

public class Theme
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "default";

    [JsonPropertyName("stylesheet")]
    public string Stylesheet { get; set; } = "style.css";

    [JsonPropertyName("template")]
    public string Template { get; set; } = "template.html";

    [JsonPropertyName("syntaxHighlightingTheme")]
    public string SyntaxHighlightingTheme { get; set; } = "default";
}
