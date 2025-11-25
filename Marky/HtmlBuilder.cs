using System.Net;
using System.Text;

namespace Marky;

/// <summary>
/// Constructs a valid HTML5 document.
/// </summary>
public class HtmlBuilder
{
    private readonly StringBuilder _bodyContent = new();
    private string _title = "Markdown Document";

    // Default CDN URLs (replace with local paths if you vend assets)
    private readonly string _highlightJsCdnUrl = "https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.8.0/highlight.min.js";
    private readonly string _highlightJsStyleCdnUrl = "https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.8.0/styles/github.min.css";

    /// <summary>
    /// Sets the title of the HTML document.
    /// </summary>
    /// <param name="title">The text to use for the document title.</param>
    public void SetTitle(string title)
    {
        _title = title;
    }

    /// <summary>
    /// Appends a line of content to the body of the HTML document.
    /// </summary>
    /// <param name="content">The HTML content to append.</param>
    public void AppendBody(string content)
    {
        _bodyContent.AppendLine(content);
    }

    /// <summary>
    /// Generates the complete HTML document as a string.
    /// </summary>
    /// <returns>The full HTML document.</returns>
    public string ToString(Dictionary<string, object> metadata, Theme theme, string themeDirectoryPath)
    {
        if (metadata.TryGetValue("title", out var titleValue) && titleValue is string title)
        {
            _title = title;
        }

        var templatePath = Path.Combine(themeDirectoryPath, theme.Template);
        var templateContent = File.ReadAllText(templatePath);

        var headExtraBuilder = new StringBuilder();
        foreach (var item in metadata)
        {
            if (item.Key.ToLower() != "title" && item.Value is string content)
            {
                headExtraBuilder.AppendLine($"  <meta name=\"{item.Key}\" content=\"{content}\">");
            }
        }

        // Inject highlight.js CSS (if enabled) before default styles so theme can override if needed
        headExtraBuilder.AppendLine($"  <link rel=\"stylesheet\" href=\"{_highlightJsStyleCdnUrl}\">");

        var highlightScriptBuilder = new StringBuilder();
        highlightScriptBuilder.AppendLine($"<script src=\"{_highlightJsCdnUrl}\" defer></script>");

        highlightScriptBuilder.AppendLine("<script>");
        highlightScriptBuilder.AppendLine("  (function(){");
        highlightScriptBuilder.AppendLine("    function initHljs(){");
        highlightScriptBuilder.AppendLine("      if (typeof hljs !== 'undefined' && typeof hljs.highlightAll === 'function') {");
        highlightScriptBuilder.AppendLine("        try { hljs.highlightAll(); } catch(e) { /* ignore highlight errors */ }");
        highlightScriptBuilder.AppendLine("      }");
        highlightScriptBuilder.AppendLine("    }");
        highlightScriptBuilder.AppendLine("    if (document.readyState === 'loading') {");
        highlightScriptBuilder.AppendLine("      document.addEventListener('DOMContentLoaded', initHljs);");
        highlightScriptBuilder.AppendLine("    } else {");
        highlightScriptBuilder.AppendLine("      initHljs();");
        highlightScriptBuilder.AppendLine("    }");
        highlightScriptBuilder.AppendLine("  })();");
        highlightScriptBuilder.AppendLine("</script>");

        if (metadata.ContainsKey("hasMath"))
        {
            var katexCss = "https://cdn.jsdelivr.net/npm/katex@0.16.9/dist/katex.min.css";
            headExtraBuilder.AppendLine($"  <link rel=\"stylesheet\" href=\"{katexCss}\">");

            var katexJs = "https://cdn.jsdelivr.net/npm/katex@0.16.9/dist/katex.min.js";
            highlightScriptBuilder.AppendLine($"<script src=\"{katexJs}\" defer></script>");
            
            var autoRenderJs = "https://cdn.jsdelivr.net/npm/katex@0.16.9/dist/contrib/auto-render.min.js";
            highlightScriptBuilder.AppendLine($"<script src=\"{autoRenderJs}\" defer></script>");

            highlightScriptBuilder.AppendLine("<script>");
            highlightScriptBuilder.AppendLine("  document.addEventListener(\"DOMContentLoaded\", function() {");
            highlightScriptBuilder.AppendLine("    if (typeof renderMathInElement === 'function') {");
            highlightScriptBuilder.AppendLine("      renderMathInElement(document.body, {");
            highlightScriptBuilder.AppendLine("        delimiters: [");
            highlightScriptBuilder.AppendLine("          {left: '$$', right: '$$', display: true},");
            highlightScriptBuilder.AppendLine("          {left: '$', right: '$', display: false}");
            highlightScriptBuilder.AppendLine("        ]");
            highlightScriptBuilder.AppendLine("      });");
            highlightScriptBuilder.AppendLine("    }");
            highlightScriptBuilder.AppendLine("  });");
            highlightScriptBuilder.AppendLine("</script>");
        }

        if (string.IsNullOrEmpty(theme.Stylesheet) || !File.Exists(Path.Combine(themeDirectoryPath, theme.Stylesheet)))
        {
            headExtraBuilder.AppendLine("  <style>");
            headExtraBuilder.AppendLine("    body { font-family: sans-serif; line-height: 1.6; padding: 2em; max-width: 800px; margin: 0 auto; }");
            headExtraBuilder.AppendLine("    code { background-color: #f4f4f4; padding: 0.2em 0.4em; margin: 0; border-radius: 3px; }");
            headExtraBuilder.AppendLine("    blockquote { border-left: 5px solid #ccc; padding-left: 1.5em; margin-left: 0; color: #666; }");
            headExtraBuilder.AppendLine("    pre { overflow-x: auto; padding: 0.8em; background: #f8f8f8; border-radius: 4px; }");
            headExtraBuilder.AppendLine("    pre code { background: transparent; padding: 0; }");
            headExtraBuilder.AppendLine("    .collapsible-section { border: 1px solid #ddd; border-radius: 6px; margin: 1em 0; overflow: hidden; }");
            headExtraBuilder.AppendLine("    .collapsible-section summary { padding: 12px 16px; background-color: #f6f8fa; cursor: pointer; font-weight: 600; border-bottom: 1px solid transparent; transition: background-color 0.2s ease; }");
            headExtraBuilder.AppendLine("    .collapsible-section summary:hover { background-color: #eaeef2; }");
            headExtraBuilder.AppendLine("    .collapsible-section[open] summary { border-bottom-color: #ddd; }");
            headExtraBuilder.AppendLine("    .collapsible-content { padding: 16px; }");
            headExtraBuilder.AppendLine("    .collapsible-content > *:first-child { margin-top: 0; }");
            headExtraBuilder.AppendLine("    .collapsible-content > *:last-child { margin-bottom: 0; }");
            // ADD COPY BUTTON STYLES (INSIDE THE STYLE BLOCK)
            headExtraBuilder.AppendLine("    .code-block-wrapper {");
            headExtraBuilder.AppendLine("        position: relative;");
            headExtraBuilder.AppendLine("        margin: 1em 0;");
            headExtraBuilder.AppendLine("    }");
            headExtraBuilder.AppendLine("    .copy-button {");
            headExtraBuilder.AppendLine("        position: absolute;");
            headExtraBuilder.AppendLine("        top: 8px;");
            headExtraBuilder.AppendLine("        right: 8px;");
            headExtraBuilder.AppendLine("        background: #f6f8fa;");
            headExtraBuilder.AppendLine("        border: 1px solid #d0d7de;");
            headExtraBuilder.AppendLine("        border-radius: 4px;");
            headExtraBuilder.AppendLine("        padding: 4px 8px;");
            headExtraBuilder.AppendLine("        font-size: 12px;");
            headExtraBuilder.AppendLine("        cursor: pointer;");
            headExtraBuilder.AppendLine("        opacity: 0;");
            headExtraBuilder.AppendLine("        transition: opacity 0.2s ease;");
            headExtraBuilder.AppendLine("    }");
            headExtraBuilder.AppendLine("    .code-block-wrapper:hover .copy-button {");
            headExtraBuilder.AppendLine("        opacity: 1;");
            headExtraBuilder.AppendLine("    }");
            headExtraBuilder.AppendLine("    .copy-button:hover {");
            headExtraBuilder.AppendLine("        background: #eaeef2;");
            headExtraBuilder.AppendLine("    }");
            headExtraBuilder.AppendLine("    .copy-button.copied {");
            headExtraBuilder.AppendLine("        background: #dafbe1;");
            headExtraBuilder.AppendLine("        border-color: #1a7f37;");
            headExtraBuilder.AppendLine("        color: #1a7f37;");
            headExtraBuilder.AppendLine("    }");
            headExtraBuilder.AppendLine("  </style>");
        }

        // Inject highlight.js script and init with copy button functionality
        highlightScriptBuilder.AppendLine("<script>");
        highlightScriptBuilder.AppendLine("  (function(){");
        highlightScriptBuilder.AppendLine("    function initHljs(){");
        highlightScriptBuilder.AppendLine("      if (typeof hljs !== 'undefined' && typeof hljs.highlightAll === 'function') {");
        highlightScriptBuilder.AppendLine("        try { hljs.highlightAll(); } catch(e) { /* ignore highlight errors */ }");
        highlightScriptBuilder.AppendLine("      }");
        highlightScriptBuilder.AppendLine("    }");
        highlightScriptBuilder.AppendLine("    ");
        highlightScriptBuilder.AppendLine("    function initCopyButtons() {");
        highlightScriptBuilder.AppendLine("      document.querySelectorAll('pre code').forEach(function(codeBlock) {");
        highlightScriptBuilder.AppendLine("        var pre = codeBlock.parentElement;");
        highlightScriptBuilder.AppendLine("        if (pre && !pre.querySelector('.copy-button')) {");
        highlightScriptBuilder.AppendLine("          // Don't add button if code block is empty");
        highlightScriptBuilder.AppendLine("          if (!codeBlock.textContent || codeBlock.textContent.trim() === '') {");
        highlightScriptBuilder.AppendLine("            return;");
        highlightScriptBuilder.AppendLine("          }");
        highlightScriptBuilder.AppendLine("          ");
        highlightScriptBuilder.AppendLine("          var wrapper = document.createElement('div');");
        highlightScriptBuilder.AppendLine("          wrapper.className = 'code-block-wrapper';");
        highlightScriptBuilder.AppendLine("          pre.parentNode.insertBefore(wrapper, pre);");
        highlightScriptBuilder.AppendLine("          wrapper.appendChild(pre);");
        highlightScriptBuilder.AppendLine("          ");
        highlightScriptBuilder.AppendLine("          var button = document.createElement('button');");
        highlightScriptBuilder.AppendLine("          button.className = 'copy-button';");
        highlightScriptBuilder.AppendLine("          button.textContent = 'Copy';");
        highlightScriptBuilder.AppendLine("          button.type = 'button';");
        highlightScriptBuilder.AppendLine("          ");
        highlightScriptBuilder.AppendLine("          // Add ARIA attributes for accessibility");
        highlightScriptBuilder.AppendLine("          button.setAttribute('aria-label', 'Copy code to clipboard');");
        highlightScriptBuilder.AppendLine("          ");
        highlightScriptBuilder.AppendLine("          // Add keyboard support");
        highlightScriptBuilder.AppendLine("          button.addEventListener('keydown', function(e) {");
        highlightScriptBuilder.AppendLine("            if (e.key === 'Enter' || e.key === ' ') {");
        highlightScriptBuilder.AppendLine("              e.preventDefault();");
        highlightScriptBuilder.AppendLine("              this.click();");
        highlightScriptBuilder.AppendLine("            }");
        highlightScriptBuilder.AppendLine("          });");
        highlightScriptBuilder.AppendLine("          ");
        highlightScriptBuilder.AppendLine("          button.addEventListener('click', function() {");
        highlightScriptBuilder.AppendLine("            var code = codeBlock.textContent || '';");
        highlightScriptBuilder.AppendLine("            // Remove trailing newline if present");
        highlightScriptBuilder.AppendLine("            code = code.replace(/\\n$/, '');");
        highlightScriptBuilder.AppendLine("            ");
        highlightScriptBuilder.AppendLine("            if (navigator.clipboard && navigator.clipboard.writeText) {");
        highlightScriptBuilder.AppendLine("              navigator.clipboard.writeText(code).then(function() {");
        highlightScriptBuilder.AppendLine("                button.textContent = 'Copied!';");
        highlightScriptBuilder.AppendLine("                button.classList.add('copied');");
        highlightScriptBuilder.AppendLine("                setTimeout(function() {");
        highlightScriptBuilder.AppendLine("                  button.textContent = 'Copy';");
        highlightScriptBuilder.AppendLine("                  button.classList.remove('copied');");
        highlightScriptBuilder.AppendLine("                }, 2000);");
        highlightScriptBuilder.AppendLine("              }).catch(function(err) {");
        highlightScriptBuilder.AppendLine("                console.error('Failed to copy: ', err);");
        highlightScriptBuilder.AppendLine("                button.textContent = 'Failed';");
        highlightScriptBuilder.AppendLine("                setTimeout(function() {");
        highlightScriptBuilder.AppendLine("                  button.textContent = 'Copy';");
        highlightScriptBuilder.AppendLine("                }, 2000);");
        highlightScriptBuilder.AppendLine("              });");
        highlightScriptBuilder.AppendLine("            } else {");
        highlightScriptBuilder.AppendLine("              // Fallback for older browsers");
        highlightScriptBuilder.AppendLine("              var textArea = document.createElement('textarea');");
        highlightScriptBuilder.AppendLine("              textArea.value = code;");
        highlightScriptBuilder.AppendLine("              document.body.appendChild(textArea);");
        highlightScriptBuilder.AppendLine("              textArea.select();");
        highlightScriptBuilder.AppendLine("              try {");
        highlightScriptBuilder.AppendLine("                document.execCommand('copy');");
        highlightScriptBuilder.AppendLine("                button.textContent = 'Copied!';");
        highlightScriptBuilder.AppendLine("                button.classList.add('copied');");
        highlightScriptBuilder.AppendLine("                setTimeout(function() {");
        highlightScriptBuilder.AppendLine("                  button.textContent = 'Copy';");
        highlightScriptBuilder.AppendLine("                  button.classList.remove('copied');");
        highlightScriptBuilder.AppendLine("                }, 2000);");
        highlightScriptBuilder.AppendLine("              } catch (err) {");
        highlightScriptBuilder.AppendLine("                console.error('Fallback copy failed: ', err);");
        highlightScriptBuilder.AppendLine("                button.textContent = 'Failed';");
        highlightScriptBuilder.AppendLine("                setTimeout(function() {");
        highlightScriptBuilder.AppendLine("                  button.textContent = 'Copy';");
        highlightScriptBuilder.AppendLine("                }, 2000);");
        highlightScriptBuilder.AppendLine("              }");
        highlightScriptBuilder.AppendLine("              document.body.removeChild(textArea);");
        highlightScriptBuilder.AppendLine("            }");
        highlightScriptBuilder.AppendLine("          });");
        highlightScriptBuilder.AppendLine("          ");
        highlightScriptBuilder.AppendLine("          pre.style.position = 'relative';");
        highlightScriptBuilder.AppendLine("          pre.appendChild(button);");
        highlightScriptBuilder.AppendLine("        }");
        highlightScriptBuilder.AppendLine("      });");
        highlightScriptBuilder.AppendLine("    }");
        highlightScriptBuilder.AppendLine("    ");
        highlightScriptBuilder.AppendLine("    function initAll() {");
        highlightScriptBuilder.AppendLine("      initHljs();");
        highlightScriptBuilder.AppendLine("      initCopyButtons();");
        highlightScriptBuilder.AppendLine("    }");
        highlightScriptBuilder.AppendLine("    ");
        highlightScriptBuilder.AppendLine("    if (document.readyState === 'loading') {");
        highlightScriptBuilder.AppendLine("      document.addEventListener('DOMContentLoaded', initAll);");
        highlightScriptBuilder.AppendLine("    } else {");
        highlightScriptBuilder.AppendLine("      initAll();");
        highlightScriptBuilder.AppendLine("    }");
        highlightScriptBuilder.AppendLine("  })();");
        highlightScriptBuilder.AppendLine("</script>");
        
        var readingHtml = string.Empty;
        if (metadata != null && metadata.ContainsKey("reading_time_text") && metadata.ContainsKey("word_count"))
        {
            var readingTimeText = WebUtility.HtmlEncode(metadata["reading_time_text"]?.ToString() ?? "");
            var wordCount = WebUtility.HtmlEncode(metadata["word_count"]?.ToString() ?? "");

            readingHtml = $@"<p class=""meta""> {readingTimeText} • {wordCount} words </p>";
        }
        
        // Compose final HTML by replacing template placeholders
        var finalHtml = templateContent
            .Replace("{{title}}", _title)
            .Replace("{{head_extra}}", headExtraBuilder.ToString())
            .Replace("{{stylesheet_path}}", theme.Stylesheet)
            .Replace("{{body}}", readingHtml + _bodyContent);

        // Inject highlight.js scripts at {{body_end}} placeholder if present
        if (finalHtml.Contains("{{body_end}}"))
        {
            finalHtml = finalHtml.Replace("{{body_end}}", highlightScriptBuilder.ToString());
        }
        else
        {
            var insert = highlightScriptBuilder.ToString();
            var bodyClose = "</body>";
            var idx = finalHtml.IndexOf(bodyClose, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                finalHtml = finalHtml.Insert(idx, insert);
            }
            else
            {
                finalHtml += insert;
            }
        }

        return finalHtml;
    }

    public string BuildHtml(string bodyContent)
    {
        var builder = new StringBuilder();
        builder.AppendLine("<!DOCTYPE html>");
        builder.AppendLine("<html lang=\"en\">");
        builder.AppendLine("<head>");
        builder.AppendLine("    <meta charset=\"UTF-8\">");
        builder.AppendLine("    <meta name=\"viewport\" content=\"width=device-width, initial-scale=1.0\">");
        builder.AppendLine("    <title>Converted Markdown</title>");
        builder.AppendLine("    <style>");
        builder.AppendLine("        body { font-family: Arial, sans-serif; line-height: 1.6; margin: 40px; }");
        // Add spoiler styles
        builder.AppendLine("        .spoiler { background-color: #333; color: transparent; border-radius: 3px; padding: 2px 6px; cursor: pointer; transition: all 0.3s ease; }");
        builder.AppendLine("        .spoiler:hover { background-color: #555; color: inherit; }");
        builder.AppendLine("        .spoiler:active { background-color: #777; }");
        builder.AppendLine("    </style>");
        builder.AppendLine("</head>");
        builder.AppendLine("<body>");
        builder.AppendLine(bodyContent);
        builder.AppendLine("</body>");
        builder.AppendLine("</html>");

        return builder.ToString();
    }
}
