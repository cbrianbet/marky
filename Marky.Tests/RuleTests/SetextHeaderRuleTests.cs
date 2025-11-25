using Xunit;

namespace Marky.Tests.RuleTests
{
    public class SetextHeaderRuleTests
    {
        private readonly MarkdownConverter _converter = new();

        [Fact]
        public void Convert_ShouldHandleSetextH1()
        {
            var markdown = "Hello World\n===";
            var expected = "<h1 id=\"hello-world\">Hello World</h1>";
            var result = _converter.Convert(markdown);
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Convert_ShouldHandleSetextH2()
        {
            var markdown = "Hello World\n---";
            var expected = "<h2 id=\"hello-world\">Hello World</h2>";
            var result = _converter.Convert(markdown);
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Convert_ShouldHandleSetextH1_WithInlineMarkdown()
        {
            var markdown = "Hello **World**\n===";
            var expected = "<h1 id=\"hello-world\">Hello <strong>World</strong></h1>";
            var result = _converter.Convert(markdown);
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Convert_ShouldHandleSetextH2_WithInlineMarkdown()
        {
            var markdown = "Hello *World*\n---";
            var expected = "<h2 id=\"hello-world\">Hello <em>World</em></h2>";
            var result = _converter.Convert(markdown);
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Convert_ShouldNotTreatHorizontalRuleAsHeader()
        {
            var markdown = "Hello World\n\n---";
            var expected = "<p>Hello World</p>\n<hr />";
            var result = _converter.Convert(markdown);
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Convert_ShouldStillCreateHorizontalRule()
        {
            var markdown = "---";
            var expected = "<hr />";
            var result = _converter.Convert(markdown);
            Assert.Equal(expected, result);
        }

        [Fact]
        public void Convert_ShouldAddSetextHeadersToHeadersList()
        {
            var markdown = "First Header\n============\n\nSome text\n\nSecond Header\n-------------";
            _converter.Convert(markdown);
            
            Assert.Equal(2, _converter.Headers.Count);
            Assert.Equal(1, _converter.Headers[0].Level);
            Assert.Equal("First Header", _converter.Headers[0].Text);
            Assert.Equal("first-header", _converter.Headers[0].Id);
            Assert.Equal(2, _converter.Headers[1].Level);
            Assert.Equal("Second Header", _converter.Headers[1].Text);
            Assert.Equal("second-header", _converter.Headers[1].Id);
        }
    }
}
