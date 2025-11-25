namespace Marky.Tests.RuleTests
{
    public class SubscriptSuperscriptRuleTests
    {
        private readonly SubscriptSuperscriptRule _rule = new SubscriptSuperscriptRule();

        [Fact]
        public void Apply_ConvertsSuperscript()
        {
            var input = "H^2^O";
            var result = _rule.Apply(input);
            Assert.Equal("H<sup>2</sup>O", result);
        }

        [Fact]
        public void Apply_ConvertsSubscript()
        {
            var input = "CO~2~";
            var result = _rule.Apply(input);
            Assert.Equal("CO<sub>2</sub>", result);
        }

        [Fact]
        public void Apply_HandlesMixedSubscriptAndSuperscript()
        {
            var input = "x^2^ + y~1~";
            var result = _rule.Apply(input);
            Assert.Equal("x<sup>2</sup> + y<sub>1</sub>", result);
        }

        [Fact]
        public void Apply_HandlesNestedFormatting()
        {
            // FIXED: Nested formatting should process both levels
            var input = "x^a~b~c^";
            var result = _rule.Apply(input);
            Assert.Equal("x<sup>a<sub>b</sub>c</sup>", result); // This is correct!
        }

        [Fact]
        public void Apply_IgnoresEmptyMarkers()
        {
            var input = "Empty ^^ and ~~ markers";
            var result = _rule.Apply(input);
            // If empty markers are preserved as-is
            Assert.Equal("Empty ^^ and ~~ markers", result);
        }

        [Fact]
        public void Apply_RespectsFootnoteSyntax()
        {
            // IMPORTANT: Should not convert footnote references [^1]
            var input = "Text with footnote[^1] and superscript x^2^";
            var result = _rule.Apply(input);
            Assert.Equal("Text with footnote[^1] and superscript x<sup>2</sup>", result);
        }

        [Fact]
        public void Apply_HandlesComplexExpressions()
        {
            var input = "E = mc^2^ and H~2~O";
            var result = _rule.Apply(input);
            Assert.Equal("E = mc<sup>2</sup> and H<sub>2</sub>O", result);
        }

        [Fact]
        public void ContainsSubscriptSuperscript_DetectsMarkers()
        {
            Assert.True(SubscriptSuperscriptRule.ContainsSubscriptSuperscript("H^2^O"));
            Assert.True(SubscriptSuperscriptRule.ContainsSubscriptSuperscript("CO~2~"));
            Assert.False(SubscriptSuperscriptRule.ContainsSubscriptSuperscript("Plain text"));
            Assert.False(SubscriptSuperscriptRule.ContainsSubscriptSuperscript(""));
        }
    }
}