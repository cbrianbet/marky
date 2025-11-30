using System.Reflection;
using Marky.Rules;
using Xunit;

namespace Marky.Tests.RuleTests;

public class DefinitionListRuleTest
{
    [Fact]
    public void SingleTermMultipleDefinitions_AllDefinitionsCollected()
    {
        var input = new List<string?>
        {
            "Apple",
            ": A fruit.",
            ": Can be red or green."
        };

        var result = DefinitionListRule.ProcessDefinitionLists(input);

        Assert.Equal(input.Count, result.Count);

        var dl = result[0];
        Assert.StartsWith("<dl>", dl);
        Assert.Contains("<dt>Apple</dt>", dl);
        Assert.Contains("<dd>A fruit.</dd>", dl);
        Assert.Contains("<dd>Can be red or green.</dd>", dl);
        Assert.EndsWith("</dl>", dl);

        Assert.Equal(string.Empty, result[1]);
        Assert.Equal(string.Empty, result[2]);
    }

    [Fact]
    public void TermWithoutDefinitions_IsUnchanged()
    {
        var input = new List<string?>
        {
            "Just text",
            "Another line"
        };

        var result = DefinitionListRule.ProcessDefinitionLists(input);

        Assert.Equal(input, result);
    }

    [Fact]
    public void ContinuousTerms_AreGroupedIntoSingleBlock()
    {
        var input = new List<string?>
        {
            "Term A",
            ": A1",
            ": A2",
            "Term B",
            ": B1",
            "Term C",
            ": C1",
        };

        var result = DefinitionListRule.ProcessDefinitionLists(input);

        Assert.Equal(input.Count, result.Count);

        var dl = result[0];
        Assert.StartsWith("<dl>", dl);
        Assert.Contains("<dt>Term A</dt>", dl);
        Assert.Contains("<dd>A1</dd>", dl);
        Assert.Contains("<dd>A2</dd>", dl);
        Assert.Contains("<dt>Term B</dt>", dl);
        Assert.Contains("<dd>B1</dd>", dl);
        Assert.Contains("<dt>Term C</dt>", dl);
        Assert.Contains("<dd>C1</dd>", dl);
        Assert.EndsWith("</dl>", dl);

        for (int i = 1; i < input.Count; i++)
            Assert.Equal(string.Empty, result[i]);
    }

    [Fact]
    public void Convert_RendersNestedBlockquoteInsideDd()
    {
        var md =
            @"Term
            : Definition start
            : > A blockquote inside the definition
            : Continued definition
            ";

        var converter = new Marky.MarkdownConverter();
        var html = converter.Convert(md);

        // The dd should contain blockquote markup (blockquote rendered inside the dd)
        Assert.Contains("<dl", html);
        Assert.Contains("<dt>Term</dt>", html);

        var dlStart = html.IndexOf("<dl>", StringComparison.OrdinalIgnoreCase);
        var dlEnd = html.IndexOf("</dl>", dlStart + 1, StringComparison.OrdinalIgnoreCase);
        Assert.True(dlStart >= 0 && dlEnd > dlStart);

        var dlContent = html[dlStart..dlEnd];
        Assert.Contains("<dd>Definition start</dd>", dlContent);
        Assert.Contains("<dd><blockquote>A blockquote inside the definition</blockquote></dd>", html);
        // the continuation is also in a <dd>
        Assert.Contains("<dd>Continued definition</dd>", dlContent);
    }
    

    [Fact]
    public void Convert_MalformedDefinition_IsTolerated_NotCrash()
    {
        var md =
            @": a lonely definition line
            A normal paragraph
            ";

        var converter = new MarkdownConverter();

        // Should not throw
        var ex = Record.Exception(() => converter.Convert(md));
        Assert.Null(ex);

        var html = converter.Convert(md);
        // The lonely def should not produce a dl - look for normal paragraph rendering
        Assert.Contains("A normal paragraph", html);
    }

    [Fact]
    public void Convert_AbbreviationStyleDefinitions_AreParsedOrRegistered()
    {
        var md =
@"*[HTML]: HyperText Markup Language

HTML stands for HTML.
";

        var converter = new Marky.MarkdownConverter();
        var html = converter.Convert(md);

        // Try to find an <abbr ...>HTML</abbr> with a title attribute containing the expansion.
        // We scan the HTML for "<abbr" then extract attributes up to the closing '>' and check the title.
        bool foundAbbr = false;
        var searchFrom = 0;
        while (true)
        {
            var abbrOpen = html.IndexOf("<abbr", searchFrom, StringComparison.OrdinalIgnoreCase);
            if (abbrOpen < 0) break;

            var abbrTagEnd = html.IndexOf('>', abbrOpen);
            if (abbrTagEnd < 0) break; // malformed; stop searching

            var tagFragment = html.Substring(abbrOpen, abbrTagEnd - abbrOpen + 1);

            // Look for title="...". We will search for title= then extract the quoted value (support ' or ")
            var titlePos = IndexOfIgnoreCase(tagFragment, "title=");
            if (titlePos >= 0)
            {
                var afterTitle = titlePos + "title=".Length;
                if (afterTitle < tagFragment.Length)
                {
                    char quoteChar = tagFragment[afterTitle];
                    if (quoteChar == '"' || quoteChar == '\'')
                    {
                        var closing = tagFragment.IndexOf(quoteChar, afterTitle + 1);
                        if (closing > afterTitle)
                        {
                            var titleValue = tagFragment.Substring(afterTitle + 1, closing - afterTitle - 1);
                            if (titleValue.IndexOf("HyperText Markup Language", StringComparison.OrdinalIgnoreCase) >= 0)
                            {
                                // Now check that the <abbr> contains the text HTML before its closing tag.
                                var abbrClose = html.IndexOf("</abbr>", abbrTagEnd + 1, StringComparison.OrdinalIgnoreCase);
                                if (abbrClose > abbrTagEnd)
                                {
                                    var inner = html.Substring(abbrTagEnd + 1, abbrClose - (abbrTagEnd + 1)).Trim();
                                    if (string.Equals(HtmlDecode(inner), "HTML", StringComparison.OrdinalIgnoreCase))
                                    {
                                        foundAbbr = true;
                                        break;
                                    }
                                }
                            }
                        }
                    }
                }
            }

            // advance search
            searchFrom = abbrTagEnd + 1;
        }

        if (foundAbbr)
        {
            // Success: abbreviation rendered in HTML
            Assert.True(true);
            return;
        }

        // Fallback: check converter.Abbreviations via reflection
        var converterType = converter.GetType();
        var abbrProp = converterType.GetProperty("Abbreviations", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (abbrProp != null)
        {
            var value = abbrProp.GetValue(converter);
            if (value is System.Collections.IDictionary dict)
            {
                var found = false;
                foreach (var key in dict.Keys)
                {
                    if (string.Equals(key.ToString(), "HTML", StringComparison.OrdinalIgnoreCase))
                    {
                        found = true;
                        var expansion = dict[key]?.ToString() ?? string.Empty;
                        Assert.Contains("HyperText Markup Language", expansion, StringComparison.OrdinalIgnoreCase);
                        break;
                    }
                }
                Assert.True(found, "Abbreviation 'HTML' was not registered in converter.Abbreviations.");
                return;
            }
        }

        Assert.Fail("Abbreviation test failed: neither <abbr> was rendered nor abbreviation registered in converter.");
    }

    // Helper: HTML-decode minimal entities we care about (handles &amp;, &lt;, &gt;, &quot;, &#39;)
    private static string HtmlDecode(string s)
    {
        if (s == null) return string.Empty;
        return s.Replace("&amp;", "&").Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&#39;", "'");
    }

    // Helper: case-insensitive IndexOf within a string
    private static int IndexOfIgnoreCase(string source, string value)
        => source?.IndexOf(value, StringComparison.OrdinalIgnoreCase) ?? -1;

}