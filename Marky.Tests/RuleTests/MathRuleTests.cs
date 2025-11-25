using Xunit;
using Marky;
using Marky.Rules;
using System.Text.RegularExpressions;

namespace Marky.Tests.RuleTests
{
    public class MathRuleTests
    {
        [Fact]
        public void InlineMath_IsDetected_And_Registered()
        {
            var converter = new MarkdownConverter();
            var rule = new MathRule(converter);
            var text = "This is $E=mc^2$ inline.";

            var result = rule.Apply(text);

            Assert.True(converter.HasMath);
            // Verify placeholder format
            Assert.Matches(@"This is __MATH_PH_[a-f0-9]{32}__ inline.", result);
        }

        [Fact]
        public void BlockMath_IsDetected_And_Registered()
        {
            var converter = new MarkdownConverter();
            var rule = new MathRule(converter);
            var text = "Block:\n$$x = \\frac{-b \\pm \\sqrt{b^2-4ac}}{2a}$$";

            var result = rule.Apply(text);

            Assert.True(converter.HasMath);
            Assert.Matches(@"Block:\n__MATH_PH_[a-f0-9]{32}__", result);
        }

        [Fact]
        public void MixedMath_IsHandledCorrectly()
        {
            var converter = new MarkdownConverter();
            var rule = new MathRule(converter);
            var text = "Inline $a$ and block $$b$.$";

            var result = rule.Apply(text);

            Assert.True(converter.HasMath);
            // Should have two placeholders
            Assert.Equal(2, Regex.Matches(result, @"__MATH_PH_[a-f0-9]{32}__").Count);
        }
    }
}