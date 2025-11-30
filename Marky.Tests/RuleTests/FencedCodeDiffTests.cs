using Xunit.Abstractions;

namespace Marky.Tests.RuleTests;

public class FencedCodeDiffTests
{
    private readonly MarkdownConverter _converter = new();

    [Fact]
    public void DiffCodeBlock_RendersAddedRemovedAndUnchangedLines()
    {
        // Arrange
        var markdown = "```diff\n" +
                       "- old line removed\n" +
                       "+ new line added\n" +
                       "  unchanged line\n" +
                       "```";

        // Act
        var html = _converter.Convert(markdown);

        // Assert: language class present
        Assert.Contains("<pre><code class=\"language-diff\">", html);

        // Removed line (leading '-' stripped, space preserved)
        Assert.Contains("<span class=\"code-line removed\"> old line removed</span>", html);

        // Added line (leading '+' stripped, space preserved)
        Assert.Contains("<span class=\"code-line added\"> new line added</span>", html);

        // Unchanged line (no added/removed class)
        Assert.Contains("<span class=\"code-line\">  unchanged line</span>", html);

        // Closing tags
        Assert.Contains("</code></pre>", html);
    }

    [Fact]
    public void DiffCodeBlock_EscapedPrefixes_AreRenderedLiterally()
    {
        // Arrange
        var markdown = "```diff\n" +
                       "\\+literal plus\n" +
                       "\\-literal minus\n" +
                       "```";

        // Act
        var html = _converter.Convert(markdown);

        // Assert: no added/removed classes at all
        Assert.DoesNotContain("code-line added", html);
        Assert.DoesNotContain("code-line removed", html);

        // Escaped prefixes should render as literal + / -
        Assert.Contains("<span class=\"code-line\">+literal plus</span>", html);
        Assert.Contains("<span class=\"code-line\">-literal minus</span>", html);
    }

    [Fact]
    public void DiffCodeBlock_PlusMinusWithLeadingSpace_AreNotTreatedAsDiffMarkers()
    {
        // Arrange
        var markdown = "```diff\n" +
                       " + not diff\n" +
                       " - also not diff\n" +
                       "```";

        // Act
        var html = _converter.Convert(markdown);

        // Assert: these should be treated as normal lines (no added/removed)
        Assert.DoesNotContain("code-line added", html);
        Assert.DoesNotContain("code-line removed", html);

        // Leading space + sign preserved exactly
        Assert.Contains("<span class=\"code-line\"> + not diff</span>", html);
        Assert.Contains("<span class=\"code-line\"> - also not diff</span>", html);
    }

    [Fact]
    public void DiffCodeBlock_MixedSequence_RendersAllCorrectly()
    {
        // Arrange
        var markdown = "```diff\n" +
                       "- removed 1\n" +
                       "- removed 2\n" +
                       "+ added 1\n" +
                       "  unchanged\n" +
                       "+ added 2\n" +
                       "```";

        // Act
        var html = _converter.Convert(markdown);

        // Assert: multiple removed
        Assert.Contains("<span class=\"code-line removed\"> removed 1</span>", html);
        Assert.Contains("<span class=\"code-line removed\"> removed 2</span>", html);

        // Multiple added
        Assert.Contains("<span class=\"code-line added\"> added 1</span>", html);
        Assert.Contains("<span class=\"code-line added\"> added 2</span>", html);

        // Unchanged line in the middle
        Assert.Contains("<span class=\"code-line\">  unchanged</span>", html);
    }

    [Fact]
    public void PatchLanguage_UsesSameDiffStyling()
    {
        // Arrange
        var markdown = "```patch\n" +
                       "- old line\n" +
                       "+ new line\n" +
                       "```";

        // Act
        var html = _converter.Convert(markdown);

        // Assert: language class
        Assert.Contains("<pre><code class=\"language-patch\">", html);

        // Diff styling still applied
        Assert.Contains("<span class=\"code-line removed\"> old line</span>", html);
        Assert.Contains("<span class=\"code-line added\"> new line</span>", html);
    }
    
    [Fact]
    public void DiffCodeBlock_WithHighlightBraces_StillAppliesDiffStyling()
    {
        // Arrange
        var markdown = "```diff {2}\n" +
                       "- removed\n" +
                       "+ added and highlighted\n" +
                       "  unchanged\n" +
                       "```";

        // Act
        var html = _converter.Convert(markdown);
        
        // Assert: block recognised as diff
        Assert.Contains("<pre><code class=\"language-diff\"", html);

        // Diff styling still applied even with {2} present
        Assert.Contains("<span class=\"code-line removed\"> removed</span>", html);
        Assert.Contains("class=\"code-line added highlighted\"> added and highlighted</span>", html);
        Assert.Contains("<span class=\"code-line\">  unchanged</span>", html);

    }
}
