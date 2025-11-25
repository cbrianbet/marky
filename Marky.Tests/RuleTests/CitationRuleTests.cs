using Marky;
using Xunit;

namespace Marky.Tests.RuleTests
{
    public class CitationRuleTests
    {
        private readonly MarkdownConverter _converter = new();

        [Fact]
        public void Convert_ShouldParseSimpleCitation()
        {
            var markdown = "According to research [@smith2020].\n\n[@smith2020]: Smith, J. (2020). \"Title\". Journal.";
            var expected = "<p>According to research <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup>.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J. (2020). \"Title\". Journal.\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldParseMultipleCitations()
        {
            var markdown = "Research shows [@smith2020] and [@jones2021].\n\n[@smith2020]: Smith, J. (2020). \"Title\". Journal.\n[@jones2021]: Jones, A. (2021). \"Another Title\". Conference.";
            var expected = "<p>Research shows <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup> and <sup><a href=\"#cite:jones2021\" class=\"citation-ref\">[jones2021]</a></sup>.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:jones2021\">\n      <span class=\"citation-key\">[jones2021]</span> Jones, A. (2021). \"Another Title\". Conference.\n    </li>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J. (2020). \"Title\". Journal.\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldSortCitationsAlphabetically()
        {
            var markdown = "Citations: [@zebra2020], [@alpha2021], [@beta2019].\n\n[@zebra2020]: Zebra, Z. (2020). \"Z Title\".\n[@alpha2021]: Alpha, A. (2021). \"A Title\".\n[@beta2019]: Beta, B. (2019). \"B Title\".";
            var expected = "<p>Citations: <sup><a href=\"#cite:zebra2020\" class=\"citation-ref\">[zebra2020]</a></sup>, <sup><a href=\"#cite:alpha2021\" class=\"citation-ref\">[alpha2021]</a></sup>, <sup><a href=\"#cite:beta2019\" class=\"citation-ref\">[beta2019]</a></sup>.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:alpha2021\">\n      <span class=\"citation-key\">[alpha2021]</span> Alpha, A. (2021). \"A Title\".\n    </li>\n    <li id=\"cite:beta2019\">\n      <span class=\"citation-key\">[beta2019]</span> Beta, B. (2019). \"B Title\".\n    </li>\n    <li id=\"cite:zebra2020\">\n      <span class=\"citation-key\">[zebra2020]</span> Zebra, Z. (2020). \"Z Title\".\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldOnlyIncludeUsedCitationsInBibliography()
        {
            var markdown = "Research shows [@smith2020].\n\n[@smith2020]: Smith, J. (2020). \"Title\".\n[@unused2021]: Unused, U. (2021). \"Unused Title\".";
            var expected = "<p>Research shows <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup>.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J. (2020). \"Title\".\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleCitationsWithHyphensAndUnderscores()
        {
            var markdown = "See [@smith-jones_2020].\n\n[@smith-jones_2020]: Smith-Jones, K. (2020). \"Title\".";
            var expected = "<p>See <sup><a href=\"#cite:smith-jones_2020\" class=\"citation-ref\">[smith-jones_2020]</a></sup>.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:smith-jones_2020\">\n      <span class=\"citation-key\">[smith-jones_2020]</span> Smith-Jones, K. (2020). \"Title\".\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleCitationWithInlineMarkdownInDefinition()
        {
            var markdown = "Research [@smith2020].\n\n[@smith2020]: Smith, J. (2020). **Title** in *Journal*.";
            var expected = "<p>Research <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup>.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J. (2020). <strong>Title</strong> in <em>Journal</em>.\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleMultipleCitationsInSingleParagraph()
        {
            var markdown = "Studies [@a2020] [@b2021] [@c2022] show results.\n\n[@a2020]: A, A. (2020). \"A\".\n[@b2021]: B, B. (2021). \"B\".\n[@c2022]: C, C. (2022). \"C\".";
            var expected = "<p>Studies <sup><a href=\"#cite:a2020\" class=\"citation-ref\">[a2020]</a></sup> <sup><a href=\"#cite:b2021\" class=\"citation-ref\">[b2021]</a></sup> <sup><a href=\"#cite:c2022\" class=\"citation-ref\">[c2022]</a></sup> show results.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:a2020\">\n      <span class=\"citation-key\">[a2020]</span> A, A. (2020). \"A\".\n    </li>\n    <li id=\"cite:b2021\">\n      <span class=\"citation-key\">[b2021]</span> B, B. (2021). \"B\".\n    </li>\n    <li id=\"cite:c2022\">\n      <span class=\"citation-key\">[c2022]</span> C, C. (2022). \"C\".\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleCitationsWithoutDefinitions()
        {
            var markdown = "Research shows [@undefined].";
            var expected = "<p>Research shows <sup><a href=\"#cite:undefined\" class=\"citation-ref\">[undefined]</a></sup>.</p>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldNotRenderBibliographyIfNoCitationsUsed()
        {
            var markdown = "Just some text.\n\n[@smith2020]: Smith, J. (2020). \"Title\".";
            var expected = "<p>Just some text.</p>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleCitationsInDifferentParagraphs()
        {
            var markdown = "First paragraph [@smith2020].\n\nSecond paragraph [@jones2021].\n\n[@smith2020]: Smith, J. (2020). \"Title\".\n[@jones2021]: Jones, A. (2021). \"Another\".";
            var expected = "<p>First paragraph <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup>.</p>\n<p>Second paragraph <sup><a href=\"#cite:jones2021\" class=\"citation-ref\">[jones2021]</a></sup>.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:jones2021\">\n      <span class=\"citation-key\">[jones2021]</span> Jones, A. (2021). \"Another\".\n    </li>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J. (2020). \"Title\".\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleSameCitationMultipleTimes()
        {
            var markdown = "First [@smith2020] and later [@smith2020] again.\n\n[@smith2020]: Smith, J. (2020). \"Title\".";
            var expected = "<p>First <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup> and later <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup> again.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J. (2020). \"Title\".\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleCitationsWithLinks()
        {
            var markdown = "See [@smith2020].\n\n[@smith2020]: Smith, J. (2020). [Title](https://example.com).";
            var expected = "<p>See <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup>.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J. (2020). <a href=\"https://example.com\">Title</a>.\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleCitationsInHeaders()
        {
            var markdown = "# Introduction [@smith2020]\n\n[@smith2020]: Smith, J. (2020). \"Title\".";
            var expected = "<h1 id=\"introduction-smith2020\">Introduction <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup></h1>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J. (2020). \"Title\".\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleCitationsInLists()
        {
            var markdown = "- Item one [@smith2020]\n- Item two [@jones2021]\n\n[@smith2020]: Smith, J. (2020). \"Title\".\n[@jones2021]: Jones, A. (2021). \"Another\".";
            var expected = "<ul>\n<li>Item one <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup></li>\n<li>Item two <sup><a href=\"#cite:jones2021\" class=\"citation-ref\">[jones2021]</a></sup></li>\n</ul>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:jones2021\">\n      <span class=\"citation-key\">[jones2021]</span> Jones, A. (2021). \"Another\".\n    </li>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J. (2020). \"Title\".\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Convert_ShouldHandleCitationsWithLongDefinitions()
        {
            var markdown = "See [@smith2020].\n\n[@smith2020]: Smith, J., Jones, A., & Brown, K. (2020). \"A Very Long Title About Research Topics\". Journal of Computer Science, 15(3), 123-145. DOI: 10.1234/jcs.2020.123";
            var expected = "<p>See <sup><a href=\"#cite:smith2020\" class=\"citation-ref\">[smith2020]</a></sup>.</p>\n<section class=\"bibliography\">\n  <h2>Bibliography</h2>\n  <ul>\n    <li id=\"cite:smith2020\">\n      <span class=\"citation-key\">[smith2020]</span> Smith, J., Jones, A., & Brown, K. (2020). \"A Very Long Title About Research Topics\". Journal of Computer Science, 15(3), 123-145. DOI: 10.1234/jcs.2020.123\n    </li>\n  </ul>\n</section>";
            var actual = _converter.Convert(markdown);
            Assert.Equal(expected, actual);
        }
    }
}

