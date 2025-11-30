using Xunit;
using Marky.Rules;

namespace Marky.Tests.RuleTests
{
    public class AttributeRuleTests
    {
        [Fact]
        public void ImageWithWidthAndHeight()
        {
            var rule = new ImageRule();
            var markdown = "![alt text](/path/to/image.png){width=\"50\" height=\"100\"}";
            var expected = "<img src=\"/path/to/image.png\" alt=\"alt text\" width=\"50\" height=\"100\">";
            Assert.Equal(expected, rule.Apply(markdown));
        }

        [Fact]
        public void ImageWithClassAndId()
        {
            var rule = new ImageRule();
            var markdown = "![alt text](/path/to/image.png){#my-id .my-class}";
            var expected = "<img src=\"/path/to/image.png\" alt=\"alt text\" id=\"my-id\" class=\"my-class\">";
            Assert.Equal(expected, rule.Apply(markdown));
        }

        [Fact]
        public void LinkWithTargetBlank()
        {
            var rule = new LinkRule();
            // Disable external links to test manual target attribute
            rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: false);
            var markdown = "[My Link](https://example.com){target=\"_blank\"}";
            var expected = "<a href=\"https://example.com\" target=\"_blank\">My Link</a>";
            Assert.Equal(expected, rule.Apply(markdown));
        }

        [Fact]
        public void LinkWithMultipleClasses()
        {
            var rule = new LinkRule();
            // Disable external links to test classes only
            rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: false);
            var markdown = "[My Link](https://example.com){.class1 .class2}";
            var expected = "<a href=\"https://example.com\" class=\"class1 class2\">My Link</a>";
            Assert.Equal(expected, rule.Apply(markdown));
        }

        [Fact]
        public void ImageWithMixedAttributes()
        {
            var rule = new ImageRule();
            var markdown = "![alt text](/path/to/image.png){#my-id .my-class width=\"50%\"}";
            var expected = "<img src=\"/path/to/image.png\" alt=\"alt text\" id=\"my-id\" class=\"my-class\" width=\"50%\">";
            Assert.Equal(expected, rule.Apply(markdown));
        }

        [Fact]
        public void LinkWithNoAttributes()
        {
            var rule = new LinkRule();
            // Disable external links for backward compatibility with existing test expectations
            rule.Configure(rewriteMdLinks: false, openExternalLinksInNewTab: false);
            var markdown = "[My Link](https://example.com)";
            var expected = "<a href=\"https://example.com\">My Link</a>";
            Assert.Equal(expected, rule.Apply(markdown));
        }

        [Fact]
        public void ImageWithNoAttributes()
        {
            var rule = new ImageRule();
            var markdown = "![alt text](/path/to/image.png)";
            var expected = "<img src=\"/path/to/image.png\" alt=\"alt text\">";
            Assert.Equal(expected, rule.Apply(markdown));
        }
    }
}