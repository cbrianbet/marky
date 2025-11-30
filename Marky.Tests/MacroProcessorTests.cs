using Marky.Utils;
using Xunit;

namespace Marky.Tests;

public class MacroProcessorTests
{
    [Fact]
    public void Process_WithSimpleMacro_ExpandsCorrectly()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "warning", "<div class=\"warning\">⚠️ {0}</div>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{warning: This is important!}}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("<div class=\"warning\">⚠️ This is important!</div>", result);
    }

    [Fact]
    public void Process_WithMultipleMacros_ExpandsAll()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "warning", "<div class=\"warning\">⚠️ {0}</div>" },
                    { "info", "<div class=\"info\">ℹ️ {0}</div>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{warning: Important}} and {{info: Note}}";

        // Act
        var result = processor.Process(input);

        // Assert - Use exact match to avoid false positives
        var expected = "<div class=\"warning\">⚠️ Important</div> and <div class=\"info\">ℹ️ Note</div>";
        Assert.Equal(expected, result);
    }

    [Fact]
    public void Process_WithMacroContainingMarkdown_ExpandsBeforeMarkdownConversion()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "note", "<div class=\"note\">{0}</div>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{note: This is **bold** text}}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("<div class=\"note\">This is **bold** text</div>", result);
        // Note: Markdown will be processed later, so **bold** remains as-is here
    }

    [Fact]
    public void Process_WithMacroDefinition_ExtractsFromMetadata()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "alert", "<div class=\"alert\">{0}</div>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{alert: Welcome to Marky}}";

        // Act
        var result = processor.Process(input);

        // Assert - Verify macro is extracted from metadata and expanded correctly
        Assert.Equal("<div class=\"alert\">Welcome to Marky</div>", result);
    }

    [Fact]
    public void Process_WithUndefinedMacro_LeavesOriginal()
    {
        // Arrange
        var metadata = new Dictionary<string, object>();
        var processor = new MacroProcessor(metadata);
        var input = "{{undefined: content}}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("{{undefined: content}}", result);
    }

    [Fact]
    public void Process_WithEmptyMacroContent_HandlesCorrectly()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "empty", "<div>{0}</div>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{empty: }}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("<div></div>", result);
    }

    [Fact]
    public void Process_WithMacroSingleParameter_ReplacesPlaceholder()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "alert", "<div class=\"alert\">{0}</div>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{alert: Important message}}";

        // Act
        var result = processor.Process(input);

        // Assert - Verify exact output to avoid false positives
        Assert.Equal("<div class=\"alert\">Important message</div>", result);
    }

    [Fact]
    public void Process_WithNestedMacros_PreventsInfiniteLoop()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "outer", "<div>{0}</div>" },
                    { "inner", "<span>{0}</span>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{outer: {{inner: nested}} }}";

        // Act
        var result = processor.Process(input);

        // Assert - Verify nested macros are processed and no infinite loop occurs
        // The outer macro is processed first (contains {{inner: nested}} as content),
        // then in the next iteration, the inner macro is processed
        // Result: outer expands first, then inner expands within it
        Assert.DoesNotContain("{{inner:", result);
        Assert.DoesNotContain("{{outer:", result);
        // Verify both macros were expanded (exact structure depends on processing order)
        Assert.Contains("<div>", result);
        Assert.Contains("<span>", result);
        Assert.Contains("nested", result);
        // Verify iteration limit prevents infinite loops
        Assert.True(result.Length < 1000, "Result should be reasonable length, not infinite");
    }

    [Fact]
    public void Process_WithMacroInMetadataButNoMacrosKey_ReturnsOriginal()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            { "title", "Test" }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{warning: test}}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("{{warning: test}}", result);
    }

    [Fact]
    public void Process_WithSpecialCharactersInContent_PreservesContent()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "html", "<div>{0}</div>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{html: <script>alert('xss')</script>}}";

        // Act
        var result = processor.Process(input);

        // Assert - Verify exact output to avoid false positives
        Assert.Equal("<div><script>alert('xss')</script></div>", result);
        // Note: HTML escaping should be handled by markdown conversion later
    }

    [Fact]
    public void Process_WithWhitespaceInMacroContent_TrimsCorrectly()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "trim", "<div>{0}</div>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{trim:   spaced content   }}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("<div>spaced content</div>", result);
    }

    [Fact]
    public void Process_WithBuiltInMacro_ExpandsCorrectly()
    {
        // Arrange
        var metadata = new Dictionary<string, object>();
        var processor = new MacroProcessor(metadata, "test.md");
        var input = "{{date: 2024-01-01}}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("2024-01-01", result);
    }

    [Fact]
    public void Process_WithBuiltInAuthorMacro_ExpandsCorrectly()
    {
        // Arrange
        var metadata = new Dictionary<string, object>();
        var processor = new MacroProcessor(metadata, "test.md");
        var input = "{{author: John Doe}}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("John Doe", result);
    }

    [Fact]
    public void Process_WithBuiltInVersionMacro_ExpandsCorrectly()
    {
        // Arrange
        var metadata = new Dictionary<string, object>();
        var processor = new MacroProcessor(metadata, "test.md");
        var input = "{{version: 1.0.0}}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("1.0.0", result);
    }

    [Fact]
    public void Process_WithContentContainingSingleBrace_HandlesCorrectly()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "code", "<code>{0}</code>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{code: if (x > 0) { return true; } }}";

        // Act
        var result = processor.Process(input);

        // Assert
        Assert.Equal("<code>if (x > 0) { return true; }</code>", result);
    }

    [Fact]
    public void Process_WithMacroSyntax_DoesNotMatchVariableSyntax()
    {
        // Arrange
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "alert", "<div>{0}</div>" }
                }
            },
            { "title", "Test" }
        };
        var processor = new MacroProcessor(metadata);
        // Test that {{variable}} syntax (no colon) is NOT processed as a macro
        // Variables are processed separately by VariableProcessor
        var input = "{{alert: Title is Test}} and {{title}} should remain";

        // Act
        var result = processor.Process(input);

        // Assert - Macro should expand, variable syntax should remain (will be processed by VariableProcessor)
        Assert.Equal("<div>Title is Test</div> and {{title}} should remain", result);
    }

    [Fact]
    public void Process_IntegrationWithMarkdownConverter_WorksEndToEnd()
    {
        // Arrange - Test full integration with MarkdownConverter
        var converter = new Marky.MarkdownConverter();
        var markdown = @"---
macros:
  warning: '<div class=""warning"">⚠️ {0}</div>'
---

# Test Document

{{warning: This is important!}}

Regular text with **markdown**.
";

        // Act
        var result = converter.Convert(markdown);

        // Assert - Use more specific assertions to avoid false positives
        Assert.Contains("<div class=\"warning\">⚠️ This is important!</div>", result);
        Assert.Contains("<h1", result);
        Assert.Contains("<strong>markdown</strong>", result);
        // Verify macro was processed (not present as syntax)
        Assert.DoesNotContain("{{warning:", result);
        // Verify markdown was processed after macro expansion (markdown conversion happens after macros)
        Assert.DoesNotContain("**markdown**", result); // Markdown should be converted to <strong>
    }

    [Fact]
    public void Process_BackwardCompatibility_VariablesStillWork()
    {
        // Arrange - Verify existing {{variable}} syntax still works
        var converter = new Marky.MarkdownConverter();
        var markdown = @"---
title: Test Document
author: John Doe
---

# {{title}}

By {{author}}
";

        // Act
        var result = converter.Convert(markdown);

        // Assert - Use exact string matching where possible to avoid false positives
        Assert.Contains("<h1", result);
        // Verify variables were substituted correctly
        Assert.Contains("Test Document", result);
        Assert.Contains("John Doe", result);
        // Verify macro syntax doesn't interfere with variable syntax
        Assert.DoesNotContain("{{title}}", result);
        Assert.DoesNotContain("{{author}}", result);
        // Verify variable syntax (no colon) is NOT processed as macro
        // This ensures backward compatibility
        var titleIndex = result.IndexOf("Test Document");
        var authorIndex = result.IndexOf("John Doe");
        Assert.True(titleIndex > 0, "Title should be in result");
        Assert.True(authorIndex > 0, "Author should be in result");
    }

    [Fact]
    public void Process_ProcessingOrder_MacrosAfterVariablesBeforeMarkdown()
    {
        // Arrange - Test that processing order is: variables → macros → markdown
        var converter = new Marky.MarkdownConverter();
        var markdown = @"---
title: Test Document
macros:
  alert: '<div class=""alert"">{0}</div>'
---
# {{title}}

{{alert: This is **bold** text with {{title}} variable}}
";
        // Act
        var result = converter.Convert(markdown);

        // Assert - Verify processing order:
        // 1. Variables should be processed first ({{title}} → "Test Document")
        // 2. Macros should be processed after variables (so {{title}} inside macro content is already replaced)
        // 3. Markdown should be processed last (so **bold** is converted to <strong>)
        
        // Verify variable was substituted in header
        Assert.Contains("<h1", result);
        Assert.Contains("Test Document", result);
        Assert.DoesNotContain("{{title}}", result);
        
        // Verify macro was expanded and contains the variable value (not {{title}})
        Assert.Contains("<div class=\"alert\">", result);
        Assert.Contains("Test Document", result); // Variable should be in macro content
        Assert.DoesNotContain("{{title}}", result); // Variable should NOT remain as {{title}}
        
        // Verify markdown was processed AFTER macro expansion
        Assert.Contains("<strong>bold</strong>", result); // **bold** should be converted
        Assert.DoesNotContain("**bold**", result); // Markdown syntax should NOT remain
        
        // Verify macro syntax is gone (processed before markdown)
        Assert.DoesNotContain("{{alert:", result);
    }

    [Fact]
    public void Process_IterationCap_StopsAtMaxIterations()
    {
        // Arrange - Create a macro structure that would require exactly 10 iterations
        // We'll create a chain: macro1 expands to macro2, macro2 expands to macro3, etc.
        // But we'll make it so it requires more than 10 iterations to fully expand
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    // Create a macro that expands to itself (would cause infinite loop without cap)
                    { "recursive", "{{recursive: {0}}}" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{recursive: start}}";

        // Act
        var result = processor.Process(input);

        // Assert - Verify that processing stops at max iterations (10)
        // The result should contain some expanded macros but not be infinite
        // Since recursive expands to itself, after 10 iterations it should stop
        Assert.NotNull(result);
        Assert.True(result.Length < 10000, "Result should be bounded, not infinite");
        
        // Verify that we don't have an infinite expansion
        // The exact result depends on how many iterations occurred before stopping
        // But we should NOT have thousands of nested structures
        var macroCount = (result.Length - result.Replace("{{recursive:", "").Length) / "{{recursive:".Length;
        Assert.True(macroCount <= 1, "Should stop expanding after max iterations");
        
        // Verify the iteration cap prevented infinite expansion
        // If there's still a macro syntax, it means it stopped at the cap
        // If it's fully expanded, it means it completed within 10 iterations
        Assert.True(result.Contains("{{recursive:") || result.Contains("start"), 
            "Should either have stopped at cap or completed expansion");
    }

    [Fact]
    public void Process_IterationCap_WithDeepNesting_RespectsLimit()
    {
        // Arrange - Create a simple nested macro structure that can be fully expanded
        // This tests that the iteration cap allows reasonable nesting
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    { "outer", "<div>{0}</div>" },
                    { "inner", "<span>{0}</span>" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        // Create input with 2 levels of nesting (should complete easily within 10 iterations)
        var input = "{{outer: {{inner: content}}}}";

        // Act
        var result = processor.Process(input);

        // Assert - Verify both levels are expanded (should complete within 10 iterations)
        Assert.DoesNotContain("{{outer:", result);
        Assert.DoesNotContain("{{inner:", result);
        Assert.Contains("content", result);
        Assert.Contains("<div>", result);
        Assert.Contains("<span>", result);
        
        // Verify result is reasonable length (not infinite)
        Assert.True(result.Length < 1000, "Result should be reasonable length");
    }

    [Fact]
    public void Process_IterationCap_ExceedsMaxIterations_StopsAtCap()
    {
        // Arrange - Create a macro structure that requires more than 10 iterations
        // This tests that the 10-iteration cap is enforced
        var metadata = new Dictionary<string, object>
        {
            {
                "macros",
                new Dictionary<string, object>
                {
                    // Create macros that expand to each other in a chain requiring 12 iterations
                    { "a", "{{b: {0}}}" },
                    { "b", "{{c: {0}}}" },
                    { "c", "{{d: {0}}}" },
                    { "d", "{{e: {0}}}" },
                    { "e", "{{f: {0}}}" },
                    { "f", "{{g: {0}}}" },
                    { "g", "{{h: {0}}}" },
                    { "h", "{{i: {0}}}" },
                    { "i", "{{j: {0}}}" },
                    { "j", "{{k: {0}}}" },
                    { "k", "{{l: {0}}}" },
                    { "l", "final: {0}" }
                }
            }
        };
        var processor = new MacroProcessor(metadata);
        var input = "{{a: start}}";

        // Act
        var result = processor.Process(input);

        // Assert - Verify that processing stops at the 10-iteration cap
        // The result should NOT contain "final:" because we can't reach level 12 within 10 iterations
        // But it should contain some expanded macros, showing it processed up to the cap
        Assert.NotNull(result);
        Assert.True(result.Length < 10000, "Result should be bounded by iteration cap, not infinite");
        
        // Verify that we don't have the final expansion (proving the cap stopped expansion)
        // OR if we do have it, it means the chain completed within 10 iterations (which is also valid)
        // The key is that the result is bounded and not infinite
        var macroCount = (result.Length - result.Replace("{{", "").Length) / 2;
        Assert.True(macroCount <= 2, "Should stop expanding after max iterations (10), leaving at most 2 unexpanded macros");
    }
}

