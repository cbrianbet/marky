using Xunit;

namespace Marky.Tests;

/// <summary>
/// These are integration tests for the MarkdownConverter, ensuring that
/// different types of rules interact correctly.
/// </summary>
public class MarkdownConverterTests
{
    private readonly MarkdownConverter _converter = new();

    [Fact]
    public void Convert_ShouldHandleParagraphsAndHeaders()
    {
        var markdown = "This is a paragraph.\n# This is a header.";
        var result = _converter.Convert(markdown);
        Assert.Contains("<p>This is a paragraph.</p>", result);
        Assert.Contains("<h1 id=\"this-is-a-header\">This is a header.</h1>", result);
    }

    [Fact]
    public void Convert_ShouldHandleAComplexDocument()
    {
        var markdown = "# Document Title\n\n" +
                       "This is the first paragraph with **bold** text and a [link](http://a.com).\n\n" +
                       "* List item one\n" +
                       "* List item `two` with code\n\n" +
                       "> A blockquote follows the list.\n\n" +
                       "## A Subheading\n\n" +
                       "![Image alt](img.png)";

        var result = _converter.Convert(markdown);

        // Check for major elements
        Assert.Contains("<h1 id=\"document-title\">Document Title</h1>", result);
        Assert.Contains("<h2 id=\"a-subheading\">A Subheading</h2>", result);
        Assert.Contains("<p>This is the first paragraph with <strong>bold</strong> text and a <a href=\"http://a.com\">link</a>.</p>", result);
        Assert.Contains("<ul>", result);
        Assert.Contains("<li>List item one</li>", result);
        Assert.Contains("<li>List item <code>two</code> with code</li>", result);
        Assert.Contains("</ul>", result);
        Assert.Contains("<blockquote>\n<p>A blockquote follows the list.</p>\n</blockquote>", result);
        Assert.Contains("<p><img src=\"img.png\" alt=\"Image alt\"></p>", result);
    }

    [Fact]
    public void Convert_ShouldCorrectlyOpenAndCloseUnorderedLists()
    {
        var markdown = "Para 1\n* Item 1\n* Item 2\nPara 2";
        var result = _converter.Convert(markdown);

        var expected = "<p>Para 1</p>\n" +
                       "<ul>\n" +
                       "<li>Item 1</li>\n" +
                       "<li>Item 2</li>\n" +
                       "</ul>\n" +
                       "<p>Para 2</p>";

        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("# Header with :smile:", "<h1 id=\"header-with-smile\">Header with 😄</h1>")]
    [InlineData("> Blockquote with :heart:", "<blockquote>\n<p>Blockquote with ❤️</p>\n</blockquote>")]
    [InlineData("* List item with :rocket:", "<ul>\n<li>List item with 🚀</li>\n</ul>")]
    [InlineData("[Link with :star:](http://a.com)", "<p><a href=\"http://a.com\">Link with ⭐</a></p>")]
    [InlineData("**Bold :tada:**", "<p><strong>Bold 🎉</strong></p>")]
    [InlineData("`Code with :zap:`", "<p><code>Code with :zap:</code></p>")]
    [InlineData("A mix of **:heart:** and *:smile:*.", "<p>A mix of <strong>❤️</strong> and <em>😄</em>.</p>")]
    public void Convert_ShouldHandleEmojisInComplexContexts(string markdown, string expectedHtml)
    {
        var result = _converter.Convert(markdown);
        Assert.Equal(expectedHtml, result);
    }


    [Fact]
    public void Convert_HandlesAdmonitionBlocks()
    {
        var converter = new MarkdownConverter();
        var markdown = "!!! note \"Important\"\n    This is a note\n    with multiple lines\n!!!";
        var result = converter.Convert(markdown);

        // Debug: Show what we actually got
        Console.WriteLine($"=== ADMONITION TEST DEBUG ===");
        Console.WriteLine($"Input markdown: '{markdown}'");
        Console.WriteLine($"Output result: '{result}'");
        Console.WriteLine($"Result length: {result.Length}");
        Console.WriteLine($"Result is null: {result == null}");
        Console.WriteLine($"Result is empty: {result == ""}");
        Console.WriteLine($"=== END DEBUG ===");

        Assert.Contains("admonition note", result);
        Assert.Contains("Important", result);
        Assert.Contains("This is a note", result);
        Assert.Contains("with multiple lines", result);
    }

    [Fact]
    public void Convert_HandlesMultipleAdmonitionTypes()
    {
        var converter = new MarkdownConverter();
        var markdown = "!!! warning\n    Be careful\n!!!\n\n!!! tip\n    Helpful suggestion\n!!!";
        var result = converter.Convert(markdown);

        // Debug: Show what we actually got
        Console.WriteLine($"=== MULTIPLE ADMONITION TEST DEBUG ===");
        Console.WriteLine($"Input markdown: '{markdown}'");
        Console.WriteLine($"Output result: '{result}'");
        Console.WriteLine($"Result length: {result.Length}");
        Console.WriteLine($"=== END DEBUG ===");

        Assert.Contains("admonition warning", result);
        Assert.Contains("admonition tip", result);
        Assert.Contains("Be careful", result);
        Assert.Contains("Helpful suggestion", result);
    }

    [Fact]
    public void MultipleBlocksSeparatedByBlankLines_ProduceSeparateDlBlocks()
    {
        var markdown = @"
            Term 1
            : Definition 1

            Some text between blocks.

            Term 2
            : Definition 2
            ".Trim();

        var converter = new MarkdownConverter();

        var html = converter.Convert(markdown);

        int count = 0;
        int index = 0;

        while ((index = html.IndexOf("<dl>", index, StringComparison.Ordinal)) >= 0)
        {
            count++;
            index += "<dl>".Length;
        }

        // First block
        Assert.Contains("<dt>Term 1</dt>", html);
        Assert.Contains("<dd>Definition 1</dd>", html);

        // Second block
        Assert.Contains("<dt>Term 2</dt>", html);
        Assert.Contains("<dd>Definition 2</dd>", html);

        // Two separate <dl> blocks because there's a non-definition paragraph between them
        Assert.Equal(2, count);
    }

    [Fact]
    public void TwoTrailingSpaces_AlwaysProducesBr()
    {
        var converter = new MarkdownConverter { PreserveLineBreaks = true };

        // two trailing spaces at end of first line => hard break
        var markdown = "Line one  \nLine two\n\n";
        var html = converter.Convert(markdown);

        // Expect a paragraph where the first newline becomes <br>
        Assert.Contains("<p>Line one<br>\nLine two</p>", html);
    }

    [Fact]
    public void PreserveLineBreaksFlag_ProducesBrForSingleNewlines()
    {
        var converter = new MarkdownConverter { PreserveLineBreaks = true };

        var markdown = "Line A\nLine B\nLine C\n\n";
        var html = converter.Convert(markdown);

        // When preserving, every newline inside paragraph becomes a <br>
        Assert.Contains("<p>Line A<br>\nLine B<br>\nLine C</p>", html);
    }

    [Fact]
    public void DefaultBehavior_CollapsesSingleNewlines()
    {
        var converter = new MarkdownConverter { PreserveLineBreaks = false };

        var markdown = "Line A\nLine B\nLine C\n\n";
        var html = converter.Convert(markdown);

        // Default: newlines collapse into spaces
        Assert.Contains("<p>Line A Line B Line C</p>", html);
    }

    [Fact]
    public void MixedTwoSpacesAndPreserveFlag_WorksTogether()
    {
        var converter = new MarkdownConverter { PreserveLineBreaks = true };

        // A has two trailing spaces -> <br>, B single newline preserved -> <br>, C has two trailing spaces -> <br>, D last line
        var markdown = "A  \nB\nC  \nD\n\n";
        var html = converter.Convert(markdown);

        Assert.Contains("<p>A<br>\nB<br>\nC<br>\nD</p>", html);
    }

    [Fact]
    public void CodeBlocks_AreNotAffectedByParagraphLineBreakRules()
    {
        var converter = new MarkdownConverter { PreserveLineBreaks = true };

        var markdown =
            "Here is some code:\n\n" +
            "```\n" +
            "line1\n" +
            "line2\n" +
            "```\n\n" +
            "After code.";

        var html = converter.Convert(markdown);

        Assert.Contains("<pre><code", html);
        Assert.Contains("line1", html);
        Assert.Contains("line2", html);

        Assert.Contains("<p>After code.</p>", html);
    }

    [Fact]
    public void Convert_HandlesKeyboardShortcuts()
    {
        var converter = new MarkdownConverter();
        var markdown = "Press ++Enter++ to continue or ++Ctrl+Z++ to undo";
        var result = converter.Convert(markdown);

        Assert.Contains("<kbd>Enter</kbd>", result);
        Assert.Contains("<kbd>Ctrl+Z</kbd>", result);
        Assert.Contains("to continue", result);
        Assert.Contains("to undo", result);
    }

    [Fact]
    public void Convert_HandlesKeyboardShortcutsWithOtherFormatting()
    {
        var converter = new MarkdownConverter();
        var markdown = "Use **bold** and ++Ctrl+B++ for bold text";
        var result = converter.Convert(markdown);

        Assert.Contains("<strong>bold</strong>", result);
        Assert.Contains("<kbd>Ctrl+B</kbd>", result);
    }

    [Fact]
    public void Convert_HandlesComplexKeyboardShortcutsInParagraphs()
    {
        var converter = new MarkdownConverter();
        var markdown = "First paragraph with ++F1++.\n\nSecond paragraph with ++Ctrl+Alt+Del++.";
        var result = converter.Convert(markdown);

        Assert.Contains("<p>First paragraph with <kbd>F1</kbd>.</p>", result);
        Assert.Contains("<p>Second paragraph with <kbd>Ctrl+Alt+Del</kbd>.</p>", result);
    }

    [Fact]
    public void Convert_HandlesKeyboardShortcutsInLists()
    {
        var converter = new MarkdownConverter();
        var markdown = "- Use ++Ctrl+C++ to copy\n- Use ++Ctrl+V++ to paste";
        var result = converter.Convert(markdown);

        Assert.Contains("<kbd>Ctrl+C</kbd>", result);
        Assert.Contains("<kbd>Ctrl+V</kbd>", result);
        Assert.Contains("<li>", result);
    }

  [Fact]
public void Convert_WithSpoilerTags_ConvertsToSpoilerSpans()  // Remove "ToHtml"
{
    // Arrange
    var converter = new MarkdownConverter();
    var markdown = "This contains a ||spoiler|| and **bold** text.";

    // Act
    var result = converter.Convert(markdown);  // This uses the main Convert method

    // Assert
    Assert.Contains("<span class=\"spoiler\">spoiler</span>", result);
    Assert.DoesNotContain("||spoiler||", result);
}

    [Fact]
    public void Convert_HandlesSimpleCitationsInFullDocument()
    {
        var converter = new MarkdownConverter();
        var markdown = "# Research Paper\n\n" +
                       "According to recent studies [@smith2020], the results show improvement.\n\n" +
                       "[@smith2020]: Smith, J. (2020). \"Research Methods\". Journal of Science.";
        
        var result = converter.Convert(markdown);

        // Check for header
        Assert.Contains("<h1 id=\"research-paper\">Research Paper</h1>", result);
        
        // Check for citation link
        Assert.Contains("<sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup>", result);
        
        // Check for bibliography section
        Assert.Contains("<section class=\"bibliography\">", result);
        Assert.Contains("<h2>Bibliography</h2>", result);
        Assert.Contains("id=\"cite:smith2020\"", result);
        Assert.Contains("Smith, J. (2020). \"Research Methods\". Journal of Science.", result);
    }

    [Fact]
    public void Convert_HandlesMultipleCitationsWithOtherMarkdownElements()
    {
        var converter = new MarkdownConverter();
        var markdown = "# Introduction\n\n" +
                       "This paper discusses **important findings** [@smith2020].\n\n" +
                       "## Methods\n\n" +
                       "We used the approach from [@jones2021] with modifications:\n\n" +
                       "- Modified step one\n" +
                       "- Enhanced step two [@brown2019]\n\n" +
                       "> This technique has been proven effective [@smith2020].\n\n" +
                       "[@smith2020]: Smith, J. (2020). \"Title\". Journal A.\n" +
                       "[@jones2021]: Jones, A. (2021). \"Another\". Journal B.\n" +
                       "[@brown2019]: Brown, K. (2019). \"Methods\". Journal C.";
        
        var result = converter.Convert(markdown);

        // Check for headers
        Assert.Contains("<h1 id=\"introduction\">Introduction</h1>", result);
        Assert.Contains("<h2 id=\"methods\">Methods</h2>", result);
        
        // Check for inline formatting with citation
        Assert.Contains("<strong>important findings</strong>", result);
        
        // Check for citations in different contexts
        Assert.Contains("href=\"#cite:smith2020\"", result);
        Assert.Contains("href=\"#cite:jones2021\"", result);
        Assert.Contains("href=\"#cite:brown2019\"", result);
        
        // Check for list with citation
        Assert.Contains("<ul>", result);
        Assert.Contains("<li>Modified step one</li>", result);
        
        // Check for blockquote with citation
        Assert.Contains("<blockquote>", result);
        
        // Check for bibliography section with all three citations (sorted alphabetically)
        Assert.Contains("<section class=\"bibliography\">", result);
        var brownIndex = result.IndexOf("id=\"cite:brown2019\"");
        var jonesIndex = result.IndexOf("id=\"cite:jones2021\"");
        var smithIndex = result.IndexOf("id=\"cite:smith2020\"");
        
        // Verify alphabetical order in bibliography
        Assert.True(brownIndex < jonesIndex);
        Assert.True(jonesIndex < smithIndex);
    }

    [Fact]
    public void Convert_HandlesComplexDocumentWithCitationsAndFootnotes()
    {
        var converter = new MarkdownConverter();
        var markdown = "# Research\n\n" +
                       "Studies [@smith2020] show results[^1].\n\n" +
                       "## Analysis\n\n" +
                       "Further work [@jones2021] confirms this[^2].\n\n" +
                       "[^1]: First footnote text.\n" +
                       "[^2]: Second footnote text.\n" +
                       "[@smith2020]: Smith, J. (2020). \"Title\".\n" +
                       "[@jones2021]: Jones, A. (2021). \"Another\".";
        
        var result = converter.Convert(markdown);

        // Check for citations
        Assert.Contains("href=\"#cite:smith2020\"", result);
        Assert.Contains("href=\"#cite:jones2021\"", result);
        
        // Check for footnotes
        Assert.Contains("href=\"#fn:1\"", result);
        Assert.Contains("href=\"#fn:2\"", result);
        
        // Check for both footnotes section and bibliography section
        Assert.Contains("<section class=\"footnotes\">", result);
        Assert.Contains("<section class=\"bibliography\">", result);
        
        // Verify footnotes appear before bibliography
        var footnotesIndex = result.IndexOf("<section class=\"footnotes\">");
        var bibliographyIndex = result.IndexOf("<section class=\"bibliography\">");
        Assert.True(footnotesIndex < bibliographyIndex);
    }

    [Fact]
    public void Convert_HandlesCitationsInCodeBlocksAndInlineCode()
    {
        var converter = new MarkdownConverter();
        var markdown = "Use `[@citation]` for citations.\n\n" +
                       "```\n" +
                       "Text with [@example] reference\n" +
                       "```\n\n" +
                       "But this [@smith2020] should work.\n\n" +
                       "[@smith2020]: Smith, J. (2020). \"Title\".";
        
        var result = converter.Convert(markdown);

        // Citation in inline code should NOT be converted to a link
        Assert.Contains("<code>[@citation]</code>", result);
        
        // Citation reference in code block should NOT be converted to a link
        Assert.Contains("[@example]", result);
        Assert.DoesNotContain("href=\"#cite:example\"", result);
        
        // Normal citation should be converted
        Assert.Contains("href=\"#cite:smith2020\"", result);
        
        // Bibliography should only contain smith2020
        Assert.Contains("<section class=\"bibliography\">", result);
        Assert.Contains("id=\"cite:smith2020\"", result);
    }

    [Fact]
    public void Convert_HandlesCitationsInTableCells()
    {
        var converter = new MarkdownConverter();
        var markdown = "| Study | Results |\n" +
                       "|-------|----------|\n" +
                       "| Smith [@smith2020] | Positive |\n" +
                       "| Jones [@jones2021] | Negative |\n\n" +
                       "[@smith2020]: Smith, J. (2020). \"Title\".\n" +
                       "[@jones2021]: Jones, A. (2021). \"Another\".";
        
        var result = converter.Convert(markdown);

        // Check for table structure
        Assert.Contains("<table>", result);
        Assert.Contains("<thead>", result);
        Assert.Contains("<tbody>", result);
        
        // Check for citations in table cells
        Assert.Contains("href=\"#cite:smith2020\"", result);
        Assert.Contains("href=\"#cite:jones2021\"", result);
        
        // Check for bibliography
        Assert.Contains("<section class=\"bibliography\">", result);
    }

    [Fact]
    public void Convert_HandlesCitationsWithInlineMarkdownInDefinitions()
    {
        var converter = new MarkdownConverter();
        var markdown = "Research [@smith2020] shows results.\n\n" +
                       "[@smith2020]: Smith, J. (2020). **\"Important Title\"** in *Journal of Science*, `DOI:123`.";
        
        var result = converter.Convert(markdown);

        // Check citation reference
        Assert.Contains("href=\"#cite:smith2020\"", result);
        
        // Check that inline markdown in bibliography is processed
        Assert.Contains("<strong>\"Important Title\"</strong>", result);
        Assert.Contains("<em>Journal of Science</em>", result);
        Assert.Contains("<code>DOI:123</code>", result);
        
        // All should be within bibliography section
        Assert.Contains("<section class=\"bibliography\">", result);
    }

    [Fact]
    public void Convert_HandlesUnusedCitationDefinitions()
    {
        var converter = new MarkdownConverter();
        var markdown = "Research [@smith2020] shows results.\n\n" +
                       "[@smith2020]: Smith, J. (2020). \"Used Citation\".\n" +
                       "[@unused2021]: Unused, U. (2021). \"Not Referenced\".";
        
        var result = converter.Convert(markdown);

        // Check that used citation appears in bibliography
        Assert.Contains("id=\"cite:smith2020\"", result);
        Assert.Contains("Used Citation", result);
        
        // Check that unused citation does NOT appear in bibliography
        Assert.DoesNotContain("id=\"cite:unused2021\"", result);
        Assert.DoesNotContain("Not Referenced", result);
    }

    [Fact]
    public void Convert_HandlesRepeatedCitationsInDocument()
    {
        var converter = new MarkdownConverter();
        var markdown = "First mention [@smith2020].\n\n" +
                       "Second mention [@smith2020].\n\n" +
                       "Third mention [@smith2020].\n\n" +
                       "[@smith2020]: Smith, J. (2020). \"Title\".";
        
        var result = converter.Convert(markdown);

        // Check that citation appears multiple times in text
        var citationCount = System.Text.RegularExpressions.Regex.Matches(result, "href=\"#cite:smith2020\"").Count;
        Assert.Equal(3, citationCount);
        
        // Check that bibliography entry appears only once
        var bibliographyCount = System.Text.RegularExpressions.Regex.Matches(result, "id=\"cite:smith2020\"").Count;
        Assert.Equal(1, bibliographyCount);
    }

    [Fact]
    public void Convert_HandlesSimpleVariableSubstitution()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\nproduct: Marky\nversion: 2.1.0\n---\n\n" +
                       "Welcome to {{product}} v{{version}}!";
        
        var result = converter.Convert(markdown);

        Assert.Contains("<p>Welcome to Marky v2.1.0!</p>", result);
    }

    [Fact]
    public void Convert_HandlesVariablesInHeaders()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\nproduct: Marky\n---\n\n" +
                       "# {{product}} Documentation";
        
        var result = converter.Convert(markdown);

        Assert.Contains("<h1 id=\"marky-documentation\">Marky Documentation</h1>", result);
    }

    [Fact]
    public void Convert_HandlesNestedVariables()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\napp:\n  name: Marky\n  version: 2.1.0\n---\n\n" +
                       "Welcome to {{app.name}} v{{app.version}}!";
        
        var result = converter.Convert(markdown);

        Assert.Contains("<p>Welcome to Marky v2.1.0!</p>", result);
    }

    [Fact]
    public void Convert_HandlesVariablesInLists()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\nversion: 2.1.0\n---\n\n" +
                       "- Version {{version}}\n" +
                       "- Latest release";
        
        var result = converter.Convert(markdown);

        Assert.Contains("<li>Version 2.1.0</li>", result);
        Assert.Contains("<li>Latest release</li>", result);
    }

    [Fact]
    public void Convert_HandlesBuiltInYearVariable()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\n---\n\n" +
                       "Copyright {{year}}";
        
        var result = converter.Convert(markdown);

        var currentYear = DateTime.Now.Year.ToString();
        Assert.Contains($"<p>Copyright {currentYear}</p>", result);
    }

    [Fact]
    public void Convert_HandlesVariablesInTables()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\nversion: 2.1.0\nstatus: Stable\n---\n\n" +
                       "| Property | Value |\n" +
                       "|----------|-------|\n" +
                       "| Version  | {{version}} |\n" +
                       "| Status   | {{status}} |";
        
        var result = converter.Convert(markdown);

        Assert.Contains("<td>2.1.0</td>", result);
        Assert.Contains("<td>Stable</td>", result);
    }

    [Fact]
    public void Convert_HandlesVariablesWithOtherMarkdown()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\nproduct: Marky\nversion: 2.1.0\n---\n\n" +
                       "# {{product}}\n\n" +
                       "**{{product}}** is a markdown parser.\n\n" +
                       "- Version: {{version}}\n" +
                       "- Status: *Stable*\n\n" +
                       "> {{product}} is great!";
        
        var result = converter.Convert(markdown);

        Assert.Contains("<h1 id=\"marky\">Marky</h1>", result);
        Assert.Contains("<strong>Marky</strong>", result);
        Assert.Contains("<li>Version: 2.1.0</li>", result);
        Assert.Contains("<em>Stable</em>", result);
        Assert.Contains("Marky is great!", result);
    }

    [Fact]
    public void Convert_HandlesUndefinedVariables()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\nproduct: Marky\n---\n\n" +
                       "Welcome to {{product}} and {{undefined}}!";
        
        var result = converter.Convert(markdown);

        Assert.Contains("Welcome to Marky and {{undefined}}!", result);
    }

    [Fact]
    public void Convert_HandlesEmptyFrontMatterWithBuiltIns()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\n---\n\n" +
                       "Generated on {{date}}";
        
        var result = converter.Convert(markdown);

        var currentDate = DateTime.Now.ToString("yyyy-MM-dd");
        Assert.Contains($"<p>Generated on {currentDate}</p>", result);
    }

    [Fact]
    public void Convert_HandlesVariablesInBlockquotes()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\nauthor: John Doe\n---\n\n" +
                       "> This is a quote by {{author}}";
        
        var result = converter.Convert(markdown);

        Assert.Contains("This is a quote by John Doe", result);
    }

    [Fact]
    public void Convert_HandlesMultipleVariablesInSameLine()
    {
        var converter = new MarkdownConverter();
        var markdown = "---\nfirst: Hello\nsecond: World\nthird: '!'\n---\n\n" +
                       "{{first}} {{second}}{{third}}";
        
        var result = converter.Convert(markdown);

        Assert.Contains("<p>Hello World!</p>", result);
    }
    
    [Fact]
    public void Convert_AutoLinksPlainUrls_WhenEnabled()
    {
        var converter = new MarkdownConverter();
        // ensure AutoLinkRule is in _inlineRules and enabled
        var markdown = "Go to http://example.com now.";
        var html = converter.Convert(markdown);

        Assert.Contains("<a href=\"http://example.com\"", html);
    }
    
    [Fact]
    public void Paragraph_NextLineAttributeList_AppliesClassAndConsumesLine()
    {
        var markdown = "Text paragraph\n{.note}\n";
        var html = _converter.Convert(markdown);

        Assert.Contains("<p", html);
        Assert.Contains(">Text paragraph</p>", html);
        Assert.Contains("class=\"note\"", html);
        Assert.DoesNotContain("<p>{.note}</p>", html);
        Assert.DoesNotContain("{.note}", html);
    }

    [Fact]
    public void Convert_ShouldDefaultToDisabledExternalLinksForProgrammaticUse()
    {
        // Arrange: Create MarkdownConverter without calling ConfigureLinkRule() - this tests programmatic use default
        var converter = new MarkdownConverter();
        
        // Act
        var markdown = "Visit [external site](https://example.com) and [internal](/page).";
        var html = converter.Convert(markdown);
        
        // Assert: External links should NOT have target="_blank" by default (backward compatibility for programmatic use)
        // External link should not have target="_blank"
        var externalLinkPattern = @"<a\s+href=""https://example\.com""[^>]*>external site</a>";
        var externalMatch = System.Text.RegularExpressions.Regex.Match(html, externalLinkPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.True(externalMatch.Success, $"Expected external link with href='https://example.com'. Got: {html}");
        
        var externalTag = externalMatch.Value;
        Assert.False(System.Text.RegularExpressions.Regex.IsMatch(externalTag, @"target\s*=\s*""_blank""", System.Text.RegularExpressions.RegexOptions.IgnoreCase),
            $"Did not expect target=\"_blank\" in external link by default for programmatic use. Got: {externalTag}");
        Assert.False(System.Text.RegularExpressions.Regex.IsMatch(externalTag, @"rel\s*=\s*""noopener\s+noreferrer""", System.Text.RegularExpressions.RegexOptions.IgnoreCase),
            $"Did not expect rel=\"noopener noreferrer\" in external link by default for programmatic use. Got: {externalTag}");
        
        // Internal link should also not have target="_blank" (as expected)
        var internalLinkPattern = @"<a\s+href=""/page""[^>]*>internal</a>";
        var internalMatch = System.Text.RegularExpressions.Regex.Match(html, internalLinkPattern, System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        Assert.True(internalMatch.Success, $"Expected internal link with href='/page'. Got: {html}");
        
        var internalTag = internalMatch.Value;
        Assert.False(System.Text.RegularExpressions.Regex.IsMatch(internalTag, @"target\s*=\s*""_blank""", System.Text.RegularExpressions.RegexOptions.IgnoreCase),
            $"Did not expect target=\"_blank\" in internal link. Got: {internalTag}");
    }

}
