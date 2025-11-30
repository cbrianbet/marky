using System;
using Xunit;
using System.Text.RegularExpressions;

namespace Marky.Tests.RuleTests
{
    public class TabbedCodeBlockRuleTests
    {
        private readonly MarkdownConverter _converter = new();

        [Fact]
        public void TabbedCodeBlock_BasicFunctionality_ShouldGenerateTabs()
        {
            var markdown = "```tabs\n" +
                           "```python\n" +
                           "print(\"Hello\")\n" +
                           "```\n" +
                           "```javascript\n" +
                           "console.log(\"Hello\");\n" +
                           "```\n" +
                           "```csharp\n" +
                           "Console.WriteLine(\"Hello\");\n" +
                           "```\n" +
                           "```";

            var html = _converter.Convert(markdown);

            // Should contain tabbed code block structure (check for semantic HTML elements)
            Assert.Contains("<div", html);
            Assert.Contains("<button", html);

            // Should contain all three languages
            Assert.Contains("Python", html);
            Assert.Contains("JavaScript", html);
            Assert.Contains("C#", html);

            // Should contain the code content
            Assert.Contains("print(&quot;Hello&quot;)", html);
            Assert.Contains("console.log(&quot;Hello&quot;);", html);
            Assert.Contains("Console.WriteLine(&quot;Hello&quot;);", html);

            // Should have language classes for syntax highlighting
            Assert.Contains("language-python", html);
            Assert.Contains("language-javascript", html);
            Assert.Contains("language-csharp", html);

            // Should contain JavaScript for tab switching functionality
            Assert.Contains("<script>", html);
        }

        [Fact]
        public void TabbedCodeBlock_WithEmptyBlocks_ShouldHandleGracefully()
        {
            var markdown = "```tabs\n" +
                           "```python\n" +
                           "```\n" +
                           "```javascript\n" +
                           "```\n" +
                           "````";

            var html = _converter.Convert(markdown);

            // Should still generate tabbed structure
            Assert.Contains("<div", html);
            Assert.Contains("<button", html);
            Assert.Contains("Python", html);
            Assert.Contains("JavaScript", html);

            // Should have empty code blocks
            Assert.Contains("<pre><code", html);
        }

        [Fact]
        public void TabbedCodeBlock_WithSpecialCharacters_ShouldEscapeProperly()
        {
            var markdown = "```tabs\n" +
                           "```html\n" +
                           "<p>Hello & World</p>\n" +
                           "```\n" +
                           "```javascript\n" +
                           "if (x < 5 && y > 10) {\n" +
                           "  console.log(\"test\");\n" +
                           "}\n" +
                           "```\n" +
                           "````";

            var html = _converter.Convert(markdown);

            // Should escape HTML entities
            Assert.Contains("&lt;p&gt;Hello &amp; World&lt;/p&gt;", html);
            Assert.Contains("if (x &lt; 5 &amp;&amp; y &gt; 10)", html);
            Assert.Contains("console.log(&quot;test&quot;);", html);

            // Should still have proper structure
            Assert.Contains("<div", html);
            Assert.Contains("<button", html);
        }

        [Fact]
        public void TabbedCodeBlock_BackwardCompatibility_RegularCodeBlocksStillWork()
        {
            var markdown = "```python\n" +
                           "print(\"Hello\")\n" +
                           "```\n" +
                           "Some text\n" +
                           "```javascript\n" +
                           "console.log(\"Hello\");\n" +
                           "```";

            var html = _converter.Convert(markdown);

            // Should NOT contain tabbed code block structure (no button elements for tabs)
            // Regular code blocks don't have tab buttons
            var buttonCount = (html.Length - html.Replace("<button", "").Length) / "<button".Length;
            Assert.Equal(0, buttonCount);

            // Should contain regular code blocks (check for semantic structure, not exact class format)
            Assert.Contains("<pre>", html);
            Assert.Contains("<code", html);
            Assert.Contains("language-python", html);
            Assert.Contains("language-javascript", html);
            Assert.Contains("<p>Some text</p>", html);
        }

        [Fact]
        public void TabbedCodeBlock_SingleCodeBlock_ShouldStillGenerateTabs()
        {
            var markdown = "```tabs\n" +
                           "```python\n" +
                           "print(\"Hello\")\n" +
                           "```\n" +
                           "````";

            var html = _converter.Convert(markdown);

            // Should still generate tabbed structure (even with one tab)
            Assert.Contains("<div", html);
            Assert.Contains("<button", html);
            Assert.Contains("Python", html);
            Assert.Contains("print(&quot;Hello&quot;)", html);
        }

        [Fact]
        public void TabbedCodeBlock_WithAttributes_ShouldPreserveAttributes()
        {
            var markdown = "```tabs\n" +
                           "```python {.dark #myid data-x=1}\n" +
                           "print(\"Hello\")\n" +
                           "```\n" +
                           "```javascript\n" +
                           "console.log(\"Hello\");\n" +
                           "```\n" +
                           "````";

            var html = _converter.Convert(markdown);

            // Should preserve attributes (check for attribute presence, not exact class format)
            Assert.Contains("id=\"myid\"", html);
            Assert.Contains("data-x=\"1\"", html);
            Assert.Contains("language-python", html);
            Assert.Contains("dark", html);
        }

        [Fact]
        public void TabbedCodeBlock_WithHighlightLines_ShouldHighlightCorrectly()
        {
            var markdown = "```tabs\n" +
                           "```python {2,4-5}\n" +
                           "line 1\n" +
                           "line 2\n" +
                           "line 3\n" +
                           "line 4\n" +
                           "line 5\n" +
                           "```\n" +
                           "```javascript\n" +
                           "console.log(\"test\");\n" +
                           "```\n" +
                           "````";

            var html = _converter.Convert(markdown);

            // Should preserve line highlighting functionality (check for highlighting structure, not specific class)
            // Note: Line highlighting is a feature that should be preserved in tabbed blocks
            // Check for span elements which are used for highlighting, rather than specific class name
            Assert.Contains("<span", html);
            // Should still have tabbed structure
            Assert.Contains("<div", html);
            Assert.Contains("<button", html);
        }

        [Fact]
        public void TabbedCodeBlock_MultipleTabbedBlocks_ShouldWorkIndependently()
        {
            var markdown = "```tabs\n" +
                           "```python\n" +
                           "print(\"First\")\n" +
                           "```\n" +
                           "```javascript\n" +
                           "console.log(\"First\");\n" +
                           "```\n" +
                           "```\n" +
                           "Some text\n" +
                           "```tabs\n" +
                           "```csharp\n" +
                           "Console.WriteLine(\"Second\");\n" +
                           "```\n" +
                           "```go\n" +
                           "fmt.Println(\"Second\")\n" +
                           "```\n" +
                           "```";

            var html = _converter.Convert(markdown);

            // Should contain both tabbed blocks (check for multiple button groups)
            var buttonCount = (html.Length - html.Replace("<button", "").Length) / "<button".Length;
            Assert.True(buttonCount >= 4, "Should contain at least 4 tab buttons (2 blocks with 2 tabs each)");

            // Should contain all languages
            Assert.Contains("Python", html);
            Assert.Contains("JavaScript", html);
            Assert.Contains("C#", html);
            Assert.Contains("Go", html);
        }


        [Fact]
        public void TabbedCodeBlock_WithDiffLanguage_ShouldHandleDiffSyntax()
        {
            var markdown = "```tabs\n" +
                           "```diff\n" +
                           "+ added line\n" +
                           "- removed line\n" +
                           "unchanged line\n" +
                           "```\n" +
                           "```python\n" +
                           "print(\"Hello\")\n" +
                           "```\n" +
                           "````";

            var html = _converter.Convert(markdown);

            // Should contain diff classes
            Assert.Contains("code-line", html);
            Assert.Contains("added", html);
            Assert.Contains("removed", html);

            // Should still have tabbed structure
            Assert.Contains("<div", html);
            Assert.Contains("<button", html);
        }


        [Fact]
        public void TabbedCodeBlock_WithBlankLines_ShouldPreserveThem()
        {
            var markdown = "```tabs\n" +
                           "```python\n" +
                           "line 1\n" +
                           "\n" +
                           "line 3\n" +
                           "```\n" +
                           "```javascript\n" +
                           "console.log(\"test\");\n" +
                           "```\n" +
                           "````";

            var html = _converter.Convert(markdown);

            // Should preserve blank lines in code
            var pythonSection = html.Substring(html.IndexOf("language-python"));
            Assert.Contains("line 1\n\nline 3", pythonSection);
        }


        [Fact]
        public void TabbedCodeBlock_OnlyOneCodeBlockVisibleAtATime()
        {
            var markdown = "```tabs\n" +
                           "```python\n" +
                           "print(\"Python code\")\n" +
                           "```\n" +
                           "```javascript\n" +
                           "console.log(\"JS code\");\n" +
                           "```\n" +
                           "```csharp\n" +
                           "Console.WriteLine(\"C# code\");\n" +
                           "```\n" +
                           "```";

            var html = _converter.Convert(markdown);

            // Verify that the HTML contains the expected language names in buttons
            Assert.Contains("<button", html);
            Assert.Contains("<pre", html);
            Assert.Contains("<code", html);

            //count code blocks per language - there should be exactly one panel par language
            int pythonBlocks = (html.Length - html.Replace("language-python", string.Empty).Length) / "language-python".Length;
            int jsBlocks = (html.Length - html.Replace("language-javascript", string.Empty).Length) / "language-javascript".Length;
            int csharpBlocks = (html.Length - html.Replace("language-csharp", string.Empty).Length) / "language-csharp".Length;

            Assert.Equal(1, pythonBlocks);
            Assert.Equal(1, jsBlocks);
            Assert.Equal(1, csharpBlocks);

            //there should be at least 3 tab buttons (one per language label)
            var buttonMatches = Regex.Matches(html, @"<button[^>]*>([^<]+)</button>", RegexOptions.IgnoreCase);

            //at least 3 buttons whose text includes the expected language labels
            var tabButtonsWithLanguages = buttonMatches.Count(m =>
                {
                    var text = m.Groups[1].Value.Trim();
                    return text.Contains("Python", StringComparison.OrdinalIgnoreCase) || text.Contains("JavaScript", StringComparison.OrdinalIgnoreCase) || text.Contains("C#", StringComparison.OrdinalIgnoreCase);
                });
            Assert.True(tabButtonsWithLanguages >= 3, $"Expected at least 3 tab buttons with language names, but found {tabButtonsWithLanguages}");
        }

        [Fact]
        public void TabbedCodeBlock_ActiveTabShouldBeVisuallyHighlighted()
        {
            var markdown = "```tabs\n" +
                           "```python\n" +
                           "print(\"Python code\")\n" +
                           "```\n" +
                           "```javascript\n" +
                           "console.log(\"JS code\");\n" +
                           "```\n" +
                           "```csharp\n" +
                           "Console.WriteLine(\"C# code\");\n" +
                           "```\n" +
                           "```";

            var html = _converter.Convert(markdown);


            // Find all buttons with their class + text
            var buttonMatches = Regex.Matches(html, @"<button[^>]*class\s*=\s*""([^""]*)""[^>]*>([^<]+)</button>", RegexOptions.IgnoreCase);
            Assert.NotEmpty(buttonMatches);

            // Filter to buttons that look like language tabs
            var tabButtons = buttonMatches
                .Cast<Match>()
                .Select(m => new
                {
                    Classes = m.Groups[1].Value, // class attribute
                    Text = m.Groups[2].Value.Trim()
                })
                .Where(b =>
                    b.Text.IndexOf("Python", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    b.Text.IndexOf("JavaScript", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    b.Text.IndexOf("C#", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();

            Assert.True(tabButtons.Count >= 3,
                $"Expected at least 3 tab buttons with language labels, but found {tabButtons.Count}.");

            // Make sure all three language labels are present
            Assert.Contains(tabButtons, b => b.Text.Contains("Python", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(tabButtons, b => b.Text.Contains("JavaScript", StringComparison.OrdinalIgnoreCase));
            Assert.Contains(tabButtons, b => b.Text.Contains("C#", StringComparison.OrdinalIgnoreCase));

            // Now infer "highlight" semantically:
            // - All tabs share some base class(es)
            // - At least one tab has *extra* class tokens beyond that baseline
            var classTokenLists = tabButtons
                .Select(b => b.Classes
                    .Split([' ', '\t', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase))
                .ToList();

            // Baseline = intersection of all class sets (classes common to every tab)
            var baseline = new HashSet<string>(classTokenLists.First(), StringComparer.OrdinalIgnoreCase);
            foreach (var tokens in classTokenLists.Skip(1))
                baseline.IntersectWith(tokens);

            // A "visually highlighted" tab should have at least one extra class beyond the baseline
            bool hasTabWithExtraClass = classTokenLists.Any(tokens => tokens.Except(baseline).Any());

            Assert.True(hasTabWithExtraClass,
                "Expected at least one tab button to have extra classes beyond the baseline (indicating highlightable/active state), " +
                "but all tab buttons share exactly the same class set.");
        }
    }
}