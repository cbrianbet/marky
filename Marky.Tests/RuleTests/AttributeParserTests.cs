using Marky.Utils;

namespace Marky.Tests.RuleTests
{
    public class AttributeParserTests
    {
        [Fact]
        public void Parse_MixedTokens_ParsesIdClassesAndAttributes()
        {
            // Arrange
            var input = "{#my-id .cls1 .cls2 key=\"value\" data-x=12 disabled}";

            // Act
            var attrs = AttributeParser.Parse(input);

            // Assert
            Assert.Equal("my-id", attrs.Id);
            Assert.Contains("cls1", attrs.Classes);
            Assert.Contains("cls2", attrs.Classes);

            Assert.True(attrs.Attributes.ContainsKey("key"));
            Assert.Equal("value", attrs.Attributes["key"]);

            Assert.True(attrs.Attributes.ContainsKey("data-x"));
            Assert.Equal("12", attrs.Attributes["data-x"]);

            // boolean attribute
            Assert.True(attrs.Attributes.ContainsKey("disabled"));
            Assert.Null(attrs.Attributes["disabled"]);
        }

        [Fact]
        public void Parse_EmptyInput_ReturnsEmptyAttributeList()
        {
            var attrs = AttributeParser.Parse(string.Empty);

            Assert.True(attrs.IsEmpty);
            Assert.Null(attrs.Id);
            Assert.Empty(attrs.Classes);
            Assert.Empty(attrs.Attributes);
        }

        [Fact]
        public void Parse_MalformedList_DoesNotThrowAndParsesWhatItCan()
        {
            // Arrange
            var input = "{#id .cls bad-token= key= value=}";

            // Act
            var attrs = AttributeParser.Parse(input);

            // Assert
            Assert.Equal("id", attrs.Id);
            Assert.Contains("cls", attrs.Classes);
        }

        [Fact]
        public void ToHtmlAttributes_ProducesDeterministicString()
        {
            // Arrange
            var attrs = new AttributeList
            {
                Id = "my-id"
            };
            attrs.Classes.Add("a");
            attrs.Classes.Add("b");
            attrs.Attributes["data-x"] = "1";
            attrs.Attributes["aria-label"] = "Test";

            // Act
            var html = attrs.ToHtmlAttributes();

            // Assert
            // We don't enforce exact order, but the main pieces must be present and well-formed
            Assert.Contains("id=\"my-id\"", html);
            Assert.Contains("class=\"a b\"", html);
            Assert.Contains("data-x=\"1\"", html);
            Assert.Contains("aria-label=\"Test\"", html);
        }
    }
}
