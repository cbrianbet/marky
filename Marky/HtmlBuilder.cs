using System.Net;
using System.Text;
using Marky.Utils;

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

        // Inject tabbed code block CSS and JavaScript if tabbed code blocks are present
        if (metadata.ContainsKey("hasTabbedCodeBlocks"))
        {
            InjectTabbedCodeBlockStyles(headExtraBuilder);
            InjectTabbedCodeBlockScript(highlightScriptBuilder);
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
            // Progress Bar Styles
            headExtraBuilder.AppendLine("    .progress-bar-wrapper { margin: 1em 0; display: flex; align-items: center; gap: 0.5em; }");
            headExtraBuilder.AppendLine("    .progress-bar-wrapper progress { flex: 1; height: 20px; border: none; border-radius: 4px; overflow: hidden; }");
            headExtraBuilder.AppendLine("    .progress-bar-wrapper progress::-webkit-progress-bar { background-color: #e0e0e0; border-radius: 4px; }");
            headExtraBuilder.AppendLine("    .progress-bar-wrapper progress::-webkit-progress-value { background-color: #007bff; border-radius: 4px; transition: width 0.3s ease; }");
            headExtraBuilder.AppendLine("    .progress-bar-wrapper progress::-moz-progress-bar { background-color: #007bff; border-radius: 4px; }");
            headExtraBuilder.AppendLine("    .progress-bar-wrapper .progress-label { font-weight: 500; white-space: nowrap; }");
            headExtraBuilder.AppendLine("    .progress-bar-wrapper .progress-percentage { font-weight: 600; color: #333; white-space: nowrap; min-width: 3em; text-align: right; }");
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
            // Anchor link copy button styles
            headExtraBuilder.AppendLine("    .copy-anchor-link {");
            headExtraBuilder.AppendLine("        background: #f6f8fa;");
            headExtraBuilder.AppendLine("        border: 1px solid #d0d7de;");
            headExtraBuilder.AppendLine("        border-radius: 4px;");
            headExtraBuilder.AppendLine("        padding: 4px 8px;");
            headExtraBuilder.AppendLine("        font-size: 12px;");
            headExtraBuilder.AppendLine("        cursor: pointer;");
            headExtraBuilder.AppendLine("        margin-left: 4px;");
            headExtraBuilder.AppendLine("        transition: all 0.2s ease;");
            headExtraBuilder.AppendLine("        vertical-align: middle;");
            headExtraBuilder.AppendLine("    }");
            headExtraBuilder.AppendLine("    .copy-anchor-link:hover {");
            headExtraBuilder.AppendLine("        background: #eaeef2;");
            headExtraBuilder.AppendLine("        border-color: #afb8c1;");
            headExtraBuilder.AppendLine("    }");
            headExtraBuilder.AppendLine("    .copy-anchor-link:focus {");
            headExtraBuilder.AppendLine("        outline: 2px solid #0969da;");
            headExtraBuilder.AppendLine("        outline-offset: 2px;");
            headExtraBuilder.AppendLine("    }");
            headExtraBuilder.AppendLine("    .copy-anchor-link.copied {");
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
        highlightScriptBuilder.AppendLine("    function initAnchorLinkCopyButtons() {");
        highlightScriptBuilder.AppendLine("      document.querySelectorAll('.copy-anchor-link').forEach(function(button) {");
        highlightScriptBuilder.AppendLine("        if (button.dataset.initialized) return;");
        highlightScriptBuilder.AppendLine("        button.dataset.initialized = 'true';");
        highlightScriptBuilder.AppendLine("        ");
        highlightScriptBuilder.AppendLine("        // Add keyboard support");
        highlightScriptBuilder.AppendLine("        button.addEventListener('keydown', function(e) {");
        highlightScriptBuilder.AppendLine("          if (e.key === 'Enter' || e.key === ' ') {");
        highlightScriptBuilder.AppendLine("            e.preventDefault();");
        highlightScriptBuilder.AppendLine("            this.click();");
        highlightScriptBuilder.AppendLine("          }");
        highlightScriptBuilder.AppendLine("        });");
        highlightScriptBuilder.AppendLine("        ");
        highlightScriptBuilder.AppendLine("        button.addEventListener('click', function() {");
        highlightScriptBuilder.AppendLine("          var anchorId = this.getAttribute('data-anchor-id');");
        highlightScriptBuilder.AppendLine("          if (!anchorId) return;");
        highlightScriptBuilder.AppendLine("          ");
        highlightScriptBuilder.AppendLine("          // Get the full URL with anchor fragment");
        highlightScriptBuilder.AppendLine("          var fullUrl = window.location.href.split('#')[0] + '#' + anchorId;");
        highlightScriptBuilder.AppendLine("          var originalText = button.textContent;");
        highlightScriptBuilder.AppendLine("          ");
        highlightScriptBuilder.AppendLine("          if (navigator.clipboard && navigator.clipboard.writeText) {");
        highlightScriptBuilder.AppendLine("            navigator.clipboard.writeText(fullUrl).then(function() {");
        highlightScriptBuilder.AppendLine("              button.textContent = 'Copied!';");
        highlightScriptBuilder.AppendLine("              button.classList.add('copied');");
        highlightScriptBuilder.AppendLine("              setTimeout(function() {");
        highlightScriptBuilder.AppendLine("                button.textContent = originalText;");
        highlightScriptBuilder.AppendLine("                button.classList.remove('copied');");
        highlightScriptBuilder.AppendLine("              }, 2000);");
        highlightScriptBuilder.AppendLine("            }).catch(function(err) {");
        highlightScriptBuilder.AppendLine("              console.error('Failed to copy: ', err);");
        highlightScriptBuilder.AppendLine("              var originalText = button.textContent;");
        highlightScriptBuilder.AppendLine("              button.textContent = 'Failed';");
        highlightScriptBuilder.AppendLine("              setTimeout(function() {");
        highlightScriptBuilder.AppendLine("                button.textContent = originalText;");
        highlightScriptBuilder.AppendLine("              }, 2000);");
        highlightScriptBuilder.AppendLine("            });");
        highlightScriptBuilder.AppendLine("          } else {");
        highlightScriptBuilder.AppendLine("            // Fallback for older browsers");
        highlightScriptBuilder.AppendLine("            var textArea = document.createElement('textarea');");
        highlightScriptBuilder.AppendLine("            textArea.value = fullUrl;");
        highlightScriptBuilder.AppendLine("            textArea.style.position = 'fixed';");
        highlightScriptBuilder.AppendLine("            textArea.style.opacity = '0';");
        highlightScriptBuilder.AppendLine("            document.body.appendChild(textArea);");
        highlightScriptBuilder.AppendLine("            textArea.select();");
        highlightScriptBuilder.AppendLine("            try {");
        highlightScriptBuilder.AppendLine("              document.execCommand('copy');");
        highlightScriptBuilder.AppendLine("              var originalText = button.textContent;");
        highlightScriptBuilder.AppendLine("              button.textContent = 'Copied!';");
        highlightScriptBuilder.AppendLine("              button.classList.add('copied');");
        highlightScriptBuilder.AppendLine("              setTimeout(function() {");
        highlightScriptBuilder.AppendLine("                button.textContent = originalText;");
        highlightScriptBuilder.AppendLine("                button.classList.remove('copied');");
        highlightScriptBuilder.AppendLine("              }, 2000);");
        highlightScriptBuilder.AppendLine("            } catch (err) {");
        highlightScriptBuilder.AppendLine("              console.error('Fallback copy failed: ', err);");
        highlightScriptBuilder.AppendLine("              var originalText = button.textContent;");
        highlightScriptBuilder.AppendLine("              button.textContent = 'Failed';");
        highlightScriptBuilder.AppendLine("              setTimeout(function() {");
        highlightScriptBuilder.AppendLine("                button.textContent = originalText;");
        highlightScriptBuilder.AppendLine("              }, 2000);");
        highlightScriptBuilder.AppendLine("            }");
        highlightScriptBuilder.AppendLine("            document.body.removeChild(textArea);");
        highlightScriptBuilder.AppendLine("          }");
        highlightScriptBuilder.AppendLine("        });");
        highlightScriptBuilder.AppendLine("      });");
        highlightScriptBuilder.AppendLine("    }");
        highlightScriptBuilder.AppendLine("    ");
        highlightScriptBuilder.AppendLine("    function initAll() {");
        highlightScriptBuilder.AppendLine("      initHljs();");
        highlightScriptBuilder.AppendLine("      initCopyButtons();");
        highlightScriptBuilder.AppendLine("      initAnchorLinkCopyButtons();");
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

        // Generate tags HTML
        var tagsHtml = GenerateTagsHtml(metadata);
        
        // Compose final HTML by replacing template placeholders
        var finalHtml = templateContent
            .Replace("{{title}}", _title)
            .Replace("{{head_extra}}", headExtraBuilder.ToString())
            .Replace("{{stylesheet_path}}", theme.Stylesheet)
            .Replace("{{body}}", readingHtml + tagsHtml + _bodyContent);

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

    /// <summary>
    /// Generates HTML for tags display with clickable links to tag index pages.
    /// </summary>
    /// <param name="metadata">Metadata dictionary that may contain tags.</param>
    /// <returns>HTML string for tags, or empty string if no tags.</returns>
    private string GenerateTagsHtml(Dictionary<string, object>? metadata)
    {
        if (metadata == null)
        {
            return string.Empty;
        }

        var tags = TagIndexGenerator.ExtractTags(metadata);
        if (tags.Count == 0)
        {
            return string.Empty;
        }

        var tagsBuilder = new StringBuilder();
        tagsBuilder.AppendLine("<div class=\"tags\">");
        tagsBuilder.AppendLine("  <span class=\"tags-label\">Tags: </span>");

        foreach (var tag in tags)
        {
            var tagSlug = SlugGenerator.Generate(tag);
            var tagLink = $"tags/{tagSlug}.html";
            tagsBuilder.AppendLine($"  <a href=\"{HtmlEncoder.EncodeAttribute(tagLink)}\" class=\"tag-link\">{WebUtility.HtmlEncode(tag)}</a>");
        }

        tagsBuilder.AppendLine("</div>");

        // Add basic CSS for tags if not already in styles
        if (!_bodyContent.ToString().Contains(".tags"))
        {
            var tagsCss = @"
<style>
    .tags { margin: 1em 0; padding: 0.5em 0; }
    .tags-label { font-weight: bold; margin-right: 0.5em; }
    .tag-link { display: inline-block; margin: 0.2em 0.3em 0.2em 0; padding: 0.2em 0.6em; background-color: #f0f0f0; border-radius: 3px; text-decoration: none; color: #333; }
    .tag-link:hover { background-color: #e0e0e0; color: #007bff; }
</style>";
            return tagsCss + tagsBuilder.ToString();
        }

        return tagsBuilder.ToString();
    }

    /// <summary>
    /// Injects CSS styles for tabbed code blocks into the head section.
    /// </summary>
    private static void InjectTabbedCodeBlockStyles(StringBuilder headExtraBuilder)
    {
        headExtraBuilder.AppendLine("  <style>");
        headExtraBuilder.AppendLine("    .tabbed-code-block {");
        headExtraBuilder.AppendLine("      margin: 1em 0;");
        headExtraBuilder.AppendLine("      border: 1px solid #e1e4e8;");
        headExtraBuilder.AppendLine("      border-radius: 6px;");
        headExtraBuilder.AppendLine("      overflow: hidden;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    .tabbed-code-tabs {");
        headExtraBuilder.AppendLine("      display: flex;");
        headExtraBuilder.AppendLine("      background-color: #f6f8fa;");
        headExtraBuilder.AppendLine("      border-bottom: 1px solid #e1e4e8;");
        headExtraBuilder.AppendLine("      overflow-x: auto;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    .tabbed-code-tab {");
        headExtraBuilder.AppendLine("      padding: 8px 16px;");
        headExtraBuilder.AppendLine("      background: none;");
        headExtraBuilder.AppendLine("      border: none;");
        headExtraBuilder.AppendLine("      border-bottom: 2px solid transparent;");
        headExtraBuilder.AppendLine("      cursor: pointer;");
        headExtraBuilder.AppendLine("      font-size: 14px;");
        headExtraBuilder.AppendLine("      color: #586069;");
        headExtraBuilder.AppendLine("      white-space: nowrap;");
        headExtraBuilder.AppendLine("      transition: all 0.2s;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    .tabbed-code-tab:hover {");
        headExtraBuilder.AppendLine("      color: #24292e;");
        headExtraBuilder.AppendLine("      background-color: #e1e4e8;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    .tabbed-code-tab.active {");
        headExtraBuilder.AppendLine("      color: #24292e;");
        headExtraBuilder.AppendLine("      border-bottom-color: #f9826c;");
        headExtraBuilder.AppendLine("      font-weight: 500;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    .tabbed-code-contents {");
        headExtraBuilder.AppendLine("      position: relative;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    .tabbed-code-content {");
        headExtraBuilder.AppendLine("      display: none;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    .tabbed-code-content.active {");
        headExtraBuilder.AppendLine("      display: block;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    .tabbed-code-content pre {");
        headExtraBuilder.AppendLine("      margin: 0;");
        headExtraBuilder.AppendLine("      border-radius: 0;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    @media (max-width: 768px) {");
        headExtraBuilder.AppendLine("      .tabbed-code-tabs {");
        headExtraBuilder.AppendLine("        flex-wrap: wrap;");
        headExtraBuilder.AppendLine("      }");
        headExtraBuilder.AppendLine("      .tabbed-code-tab {");
        headExtraBuilder.AppendLine("        flex: 1 1 auto;");
        headExtraBuilder.AppendLine("        min-width: 80px;");
        headExtraBuilder.AppendLine("      }");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("  </style>");
    }

    /// <summary>
    /// Injects JavaScript for tabbed code block functionality.
    /// </summary>
    private static void InjectTabbedCodeBlockScript(StringBuilder scriptBuilder)
    {
        scriptBuilder.AppendLine("<script>");
        scriptBuilder.AppendLine("(function() {");
        scriptBuilder.AppendLine("  if (typeof window.switchTabbedCode !== 'undefined') return;");
        scriptBuilder.AppendLine("  ");
        scriptBuilder.AppendLine("  window.switchTabbedCode = function(containerId, targetContentId) {");
        scriptBuilder.AppendLine("    var container = document.getElementById(containerId);");
        scriptBuilder.AppendLine("    if (!container) return;");
        scriptBuilder.AppendLine("    ");
        scriptBuilder.AppendLine("    // Hide all content divs");
        scriptBuilder.AppendLine("    var contents = container.querySelectorAll('.tabbed-code-content');");
        scriptBuilder.AppendLine("    contents.forEach(function(content) {");
        scriptBuilder.AppendLine("      content.classList.remove('active');");
        scriptBuilder.AppendLine("    });");
        scriptBuilder.AppendLine("    ");
        scriptBuilder.AppendLine("    // Remove active class from all tabs");
        scriptBuilder.AppendLine("    var tabs = container.querySelectorAll('.tabbed-code-tab');");
        scriptBuilder.AppendLine("    tabs.forEach(function(tab) {");
        scriptBuilder.AppendLine("      tab.classList.remove('active');");
        scriptBuilder.AppendLine("    });");
        scriptBuilder.AppendLine("    ");
        scriptBuilder.AppendLine("    // Show target content");
        scriptBuilder.AppendLine("    var targetContent = document.getElementById(targetContentId);");
        scriptBuilder.AppendLine("    if (targetContent) {");
        scriptBuilder.AppendLine("      targetContent.classList.add('active');");
        scriptBuilder.AppendLine("    }");
        scriptBuilder.AppendLine("    ");
        scriptBuilder.AppendLine("    // Activate clicked tab");
        scriptBuilder.AppendLine("    var clickedTab = container.querySelector('[data-tab-target=\"' + targetContentId + '\"]');");
        scriptBuilder.AppendLine("    if (clickedTab) {");
        scriptBuilder.AppendLine("      clickedTab.classList.add('active');");
        scriptBuilder.AppendLine("    }");
        scriptBuilder.AppendLine("  };");
        scriptBuilder.AppendLine("})();");
        scriptBuilder.AppendLine("</script>");
    }
}
