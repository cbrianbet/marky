using Marky;
using Xunit;
using Xunit.Abstractions;

namespace Marky.Tests.RuleTests
{
    public class ImageAttributeListTests
    {
        private readonly ITestOutputHelper _testOutputHelper;
        private readonly MarkdownConverter _converter = new();

        public ImageAttributeListTests(ITestOutputHelper testOutputHelper)
        {
            _testOutputHelper = testOutputHelper;
        }

        [Fact]
        public void Image_SameLineAttributeList_AppliesIdClassAndDataAttributes()
        {
            // Arrange
            var markdown = "![Alt text](image.png){#img-id .img .rounded data-role=logo}";

            // Act
            var html = _converter.Convert(markdown);

            // Assert
            Assert.Contains("<img", html);
            Assert.Contains("src=\"image.png\"", html);
            Assert.Contains("alt=\"Alt text\"", html);

            // Attributes from the list
            Assert.Contains("id=\"img-id\"", html);
            Assert.Contains("class=\"img rounded\"", html); // or merged equivalent
            Assert.Contains("data-role=\"logo\"", html);

            // Attribute list should not appear literally
            Assert.DoesNotContain("{#img-id .img .rounded data-role=logo}", html);
        }

        [Fact]
        public void Image_WithTitleAndAttributes_PreservesTitle()
        {
            // Arrange
            var markdown = "![Alt](image.png \"Title here\"){.thumb}";

            // Act
            var html = _converter.Convert(markdown);
            _testOutputHelper.WriteLine(html);

            // Assert
            Assert.Contains("<img", html);
            Assert.Contains("src=\"image.png\"", html);
            Assert.Contains("alt=\"Alt\"", html);
            Assert.Contains("title=\"Title here\"", html);
            Assert.Contains("class=\"thumb\"", html);
        }

        [Fact]
        public void Image_MalformedAttributeList_DoesNotBreakImage()
        {
            // Arrange
            var markdown = "![Alt](image.png){#id .cls broken= }";

            // Act
            var html = _converter.Convert(markdown);

            // Assert: at least src/alt remain valid and no raw attribute list leaks
            Assert.Contains("<img", html);
            Assert.Contains("src=\"image.png\"", html);
            Assert.Contains("alt=\"Alt\"", html);
            Assert.DoesNotContain("{#id .cls broken= }", html);
        }
    }
}
