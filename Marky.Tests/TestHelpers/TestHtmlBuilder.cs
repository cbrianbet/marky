using System.Text;
using Marky;

namespace Marky.Tests.TestHelpers;

public class TestHtmlBuilder
{
    private readonly StringBuilder _bodyContent = new();
    private string _title = "Test Document";

    public void SetTitle(string title)
    {
        _title = title;
    }

    public void AppendBody(string content)
    {
        _bodyContent.AppendLine(content);
    }

    // Parameterless overload for tests
    public string GenerateForTest()
    {
        return GenerateForTest(null);
    }

    // Your existing method with nullable parameter  
    public string GenerateForTest(Dictionary<string, object>? metadata = null)
    {
        metadata ??= new Dictionary<string, object>();

        var templateContent = @"<!DOCTYPE html>
<html>
<head>
    <title>{{title}}</title>
    {{head_extra}}
</head>
<body>
    {{body}}
    {{body_end}}
</body>
</html>";

        if (metadata.TryGetValue("title", out var titleValue) && titleValue is string title)
        {
            _title = title;
        }

        var headExtraBuilder = new StringBuilder();


        // Add highlight.js CSS
        headExtraBuilder.AppendLine($"  <link rel=\"stylesheet\" href=\"https://cdnjs.cloudflare.com/ajax/libs/highlight.js/11.8.0/styles/github.min.css\">");

        // Add default styles including copy buttons
        headExtraBuilder.AppendLine("  <style>");
        headExtraBuilder.AppendLine("    body { font-family: sans-serif; line-height: 1.6; padding: 2em; max-width: 800px; margin: 0 auto; }");
        headExtraBuilder.AppendLine("    pre { overflow-x: auto; padding: 0.8em; background: #f8f8f8; border-radius: 4px; }");
        headExtraBuilder.AppendLine("    .code-block-wrapper { position: relative; margin: 1em 0; }");
        headExtraBuilder.AppendLine("    .copy-button {");
        headExtraBuilder.AppendLine("        position: absolute; top: 8px; right: 8px; background: #f6f8fa;");
        headExtraBuilder.AppendLine("        border: 1px solid #d0d7de; border-radius: 4px; padding: 4px 8px;");
        headExtraBuilder.AppendLine("        font-size: 12px; cursor: pointer; opacity: 0; transition: opacity 0.2s ease;");
        headExtraBuilder.AppendLine("    }");
        headExtraBuilder.AppendLine("    .code-block-wrapper:hover .copy-button { opacity: 1; }");
        headExtraBuilder.AppendLine("    .copy-button.copied { background: #dafbe1; border-color: #1a7f37; color: #1a7f37; }");
        headExtraBuilder.AppendLine("  </style>");

        // Copy button JavaScript
        var scriptBuilder = new StringBuilder();
        scriptBuilder.AppendLine("<script>");
        scriptBuilder.AppendLine("  document.addEventListener('DOMContentLoaded', function() {");
        scriptBuilder.AppendLine("    function initCopyButtons() {");
        scriptBuilder.AppendLine("      document.querySelectorAll('pre code').forEach(function(codeBlock) {");
        scriptBuilder.AppendLine("        var pre = codeBlock.parentElement;");
        scriptBuilder.AppendLine("        if (pre && !pre.querySelector('.copy-button')) {");
        scriptBuilder.AppendLine("          if (!codeBlock.textContent || codeBlock.textContent.trim() === '') return;");
        scriptBuilder.AppendLine("          var wrapper = document.createElement('div');");
        scriptBuilder.AppendLine("          wrapper.className = 'code-block-wrapper';");
        scriptBuilder.AppendLine("          pre.parentNode.insertBefore(wrapper, pre);");
        scriptBuilder.AppendLine("          wrapper.appendChild(pre);");
        scriptBuilder.AppendLine("          var button = document.createElement('button');");
        scriptBuilder.AppendLine("          button.className = 'copy-button';");
        scriptBuilder.AppendLine("          button.textContent = 'Copy';");
        scriptBuilder.AppendLine("          button.type = 'button';");
        scriptBuilder.AppendLine("          button.setAttribute('aria-label', 'Copy code to clipboard');");
        scriptBuilder.AppendLine("          button.addEventListener('keydown', function(e) {");
        scriptBuilder.AppendLine("            if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); this.click(); }");
        scriptBuilder.AppendLine("          });");
        scriptBuilder.AppendLine("          button.addEventListener('click', function() {");
        scriptBuilder.AppendLine("            var code = codeBlock.textContent || '';");
        scriptBuilder.AppendLine("            code = code.replace(/\\\\n$/, '');");
        scriptBuilder.AppendLine("            if (navigator.clipboard && navigator.clipboard.writeText) {");
        scriptBuilder.AppendLine("              navigator.clipboard.writeText(code).then(function() {");
        scriptBuilder.AppendLine("                button.textContent = 'Copied!';");
        scriptBuilder.AppendLine("                button.classList.add('copied');");
        scriptBuilder.AppendLine("                setTimeout(function() {");
        scriptBuilder.AppendLine("                  button.textContent = 'Copy';");
        scriptBuilder.AppendLine("                  button.classList.remove('copied');");
        scriptBuilder.AppendLine("                }, 2000);");
        scriptBuilder.AppendLine("              }).catch(function(err) {");
        scriptBuilder.AppendLine("                button.textContent = 'Failed';");
        scriptBuilder.AppendLine("                setTimeout(function() {");
        scriptBuilder.AppendLine("                  button.textContent = 'Copy';");
        scriptBuilder.AppendLine("                }, 2000);");
        scriptBuilder.AppendLine("              });");
        scriptBuilder.AppendLine("            } else {");
        scriptBuilder.AppendLine("              var textArea = document.createElement('textarea');");
        scriptBuilder.AppendLine("              textArea.value = code;");
        scriptBuilder.AppendLine("              document.body.appendChild(textArea);");
        scriptBuilder.AppendLine("              textArea.select();");
        scriptBuilder.AppendLine("              try {");
        scriptBuilder.AppendLine("                document.execCommand('copy');");
        scriptBuilder.AppendLine("                button.textContent = 'Copied!';");
        scriptBuilder.AppendLine("                button.classList.add('copied');");
        scriptBuilder.AppendLine("                setTimeout(function() {");
        scriptBuilder.AppendLine("                  button.textContent = 'Copy';");
        scriptBuilder.AppendLine("                  button.classList.remove('copied');");
        scriptBuilder.AppendLine("                }, 2000);");
        scriptBuilder.AppendLine("              } catch (err) {");
        scriptBuilder.AppendLine("                button.textContent = 'Failed';");
        scriptBuilder.AppendLine("                setTimeout(function() {");
        scriptBuilder.AppendLine("                  button.textContent = 'Copy';");
        scriptBuilder.AppendLine("                }, 2000);");
        scriptBuilder.AppendLine("              }");
        scriptBuilder.AppendLine("              document.body.removeChild(textArea);");
        scriptBuilder.AppendLine("            }");
        scriptBuilder.AppendLine("          });");
        scriptBuilder.AppendLine("          pre.style.position = 'relative';");
        scriptBuilder.AppendLine("          pre.appendChild(button);");
        scriptBuilder.AppendLine("        }");
        scriptBuilder.AppendLine("      });");
        scriptBuilder.AppendLine("    }");
        scriptBuilder.AppendLine("    initCopyButtons();");
        scriptBuilder.AppendLine("  });");
        scriptBuilder.AppendLine("</script>");

        var finalHtml = templateContent
            .Replace("{{title}}", _title)
            .Replace("{{head_extra}}", headExtraBuilder.ToString())
            .Replace("{{body}}", _bodyContent.ToString())
            .Replace("{{body_end}}", scriptBuilder.ToString());

        return finalHtml;
    }
}