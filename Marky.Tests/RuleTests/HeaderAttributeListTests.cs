using Marky;
using Xunit;

namespace Marky.Tests.RuleTests
{
    public class HeaderAttributeListTests
    {
        private readonly MarkdownConverter _converter = new();

        [Fact]
        public void Header_SameLineAttributeList_AppliesAttributesToHeader()
        {
            // Arrange
            var markdown = "# Header {#custom-id .highlight data-x=1}";

            // Act
            _converter.AutoGenerateHeaderIds = true;
            var html = _converter.Convert(markdown);

            // Assert
            Assert.Contains("<h1", html);
            Assert.Contains("id=\"custom-id\"", html);
            Assert.Contains("class=\"highlight\"", html);
            Assert.Contains("data-x=\"1\"", html);

            // text is still correct
            Assert.Contains(">Header", html);

            // anchor is rendered and uses the provided id
            Assert.Contains("<a href=\"#custom-id\"", html);
            Assert.Contains("class=\"header-anchor\"", html);

            // attribute list is consumed, not rendered as literal text
            Assert.DoesNotContain("{#custom-id .highlight data-x=1}", html);
            Assert.DoesNotContain("<p>{#custom-id .highlight data-x=1}</p>", html);
        }

        [Fact]
        public void Header_AttributeListId_TakesPrecedenceOverGeneratedSlug()
        {
            // Arrange
            var markdown = "# My Header {#my-custom-id}";

            // Act
            var html = _converter.Convert(markdown);

            // Assert
            Assert.Contains("id=\"my-custom-id\"", html);
            Assert.DoesNotContain("id=\"my-header\"", html); // the default slug would be "my-header"
        }

        [Fact]
        public void MultipleHeaders_WithAndWithoutAttributeIds_GenerateUniqueIds()
        {
            // Arrange
            var markdown = @"
# Header {#header}
# Header
";

            // Act
            var html = _converter.Convert(markdown);

            // Assert
            // First header uses explicit id
            Assert.Contains("<h1 id=\"header\">Header", html);

            // Second header gets an auto-generated unique id (e.g. header-1)
            Assert.Contains("<h1 id=\"header-1\">Header", html);
        }
    }
}
