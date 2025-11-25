using Marky.Tests.TestHelpers;
using Xunit;

namespace Marky.Tests.RuleTests;

public class CopyButtonTests
{
    [Fact]
    public void HtmlBuilder_IncludesCopyButtonCSS()
    {
        // Arrange
        var builder = new TestHtmlBuilder();
        
        // Act
        var result = builder.GenerateForTest();
        
        // Assert
        Assert.Contains(".copy-button", result);
        Assert.Contains(".code-block-wrapper", result);
        Assert.Contains("position: absolute", result);
        Assert.Contains("Copied!", result);
    }

    [Fact]
    public void HtmlBuilder_IncludesCopyButtonJavaScript()
    {
        // Arrange
        var builder = new TestHtmlBuilder();
        
        // Act
        var result = builder.GenerateForTest();
        
        // Assert
        Assert.Contains("initCopyButtons", result);
        Assert.Contains("navigator.clipboard.writeText", result);
        Assert.Contains("addEventListener('click'", result);
    }

    [Fact]
    public void HtmlBuilder_CopyButton_HasAccessibilityFeatures()
    {
        // Arrange
        var builder = new TestHtmlBuilder();
        
        // Act
        var result = builder.GenerateForTest();
        
        // Assert
        Assert.Contains("setAttribute('aria-label', 'Copy code to clipboard')", result);
        Assert.Contains("addEventListener('keydown'", result);
        Assert.Contains("e.key === 'Enter'", result);
    }

    [Fact]
    public void HtmlBuilder_CopyButton_HasFallbackForOlderBrowsers()
    {
        // Arrange
        var builder = new TestHtmlBuilder();
        
        // Act
        var result = builder.GenerateForTest();
        
        // Assert
        Assert.Contains("document.execCommand('copy')", result);
        Assert.Contains("textArea", result);
    }

    [Fact]
    public void HtmlBuilder_CopyButton_SkipsEmptyCodeBlocks()
    {
        // Arrange
        var builder = new TestHtmlBuilder();
        
        // Act
        var result = builder.GenerateForTest();
        
        // Assert
        Assert.Contains("textContent.trim() === ''", result);
    }

    [Fact]
    public void HtmlBuilder_CopyButton_HandlesMultipleCodeBlocks()
    {
        // Arrange
        var builder = new TestHtmlBuilder();
        builder.AppendBody("<pre><code>First code block</code></pre>");
        builder.AppendBody("<pre><code class=\"language-csharp\">Second code block</code></pre>");
        
        // Act
        var result = builder.GenerateForTest();
        
        // Assert
        Assert.Contains("querySelectorAll('pre code')", result);
        Assert.Contains("forEach", result);
        Assert.Contains("First code block", result);
        Assert.Contains("Second code block", result);
    }
}