using Marky;
using Xunit;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Marky.Tests.RuleTests
{
    public class AdmonitionRuleTests
    {
        private readonly AdmonitionRule _rule = new AdmonitionRule();

        [Fact]
        public void ShouldParse_DetectsAdmonitionStart()
        {
            Assert.True(_rule.ShouldParse("!!! note"));
            Assert.True(_rule.ShouldParse("!!! warning \"Important\""));
            Assert.False(_rule.ShouldParse("Regular text"));
        }

        [Fact]
        public void IsAdmonitionBlock_DetectsStartAndEnd()
        {
            Assert.True(AdmonitionRule.IsAdmonitionBlock("!!! note"));
            Assert.True(AdmonitionRule.IsAdmonitionBlock("!!! warning \"Title\""));
            Assert.True(AdmonitionRule.IsAdmonitionBlock("!!!"));
            Assert.False(AdmonitionRule.IsAdmonitionBlock("Regular text"));
        }

        [Fact]
        public void ShouldContinue_DuringAdmonitionBlock()
        {
            var rule = new AdmonitionRule();
            var builder = CreateTestHtmlBuilder();
            var context = new List<string>();

            rule.Parse("!!! note", builder, context);
            Assert.True(rule.ShouldContinue("    Content line"));
            Assert.True(rule.ShouldContinue("    Another line"));
            Assert.True(rule.ShouldContinue("!!!"));
        }

        [Fact]
        public void Parse_CreatesNoteAdmonition()
        {
            var builder = CreateTestHtmlBuilder();
            var context = new List<string>();

            _rule.Parse("!!! note", builder, context);
            _rule.Parse("    This is a note", builder, context);
            _rule.Parse("    with multiple lines", builder, context);
            _rule.Parse("!!!", builder, context);

            var result = GetBuilderContent(builder);
            Assert.Contains("admonition note", result);
            Assert.Contains("admonition-title", result);
            Assert.Contains("This is a note", result);
            Assert.Contains("with multiple lines", result);
        }

        [Fact]
        public void Parse_CreatesCustomTitleAdmonition()
        {
            var builder = CreateTestHtmlBuilder();
            var context = new List<string>();

            _rule.Parse("!!! warning \"Important Notice\"", builder, context);
            _rule.Parse("    Pay attention to this", builder, context);
            _rule.Parse("!!!", builder, context);

            var result = GetBuilderContent(builder);
            Assert.Contains("admonition warning", result);
            Assert.Contains("Important Notice", result);
            Assert.Contains("Pay attention to this", result);
        }

        [Fact]
        public void Parse_HandlesDifferentAdmonitionTypes()
        {
            var builder = CreateTestHtmlBuilder();
            var context = new List<string>();

            _rule.Parse("!!! danger", builder, context);
            _rule.Parse("    Critical issue", builder, context);
            _rule.Parse("!!!", builder, context);

            var result = GetBuilderContent(builder);
            Assert.Contains("admonition danger", result);
            Assert.Contains("Danger", result);
            Assert.Contains("Critical issue", result);
        }

        private HtmlBuilder CreateTestHtmlBuilder()
        {
            return new HtmlBuilder();
        }

        private string GetBuilderContent(HtmlBuilder builder)
        {
            // Create a simple theme directory for testing
            var testThemeDir = Path.Combine(Directory.GetCurrentDirectory(), "TestThemes");
            Directory.CreateDirectory(testThemeDir);

            var templatePath = Path.Combine(testThemeDir, "template.html");
            File.WriteAllText(templatePath, "{{body}}");

            var theme = new Theme { Template = "template.html", Stylesheet = "" };

            try
            {
                return builder.ToString(new Dictionary<string, object>(), theme, testThemeDir);
            }
            finally
            {
                // Cleanup
                if (File.Exists(templatePath))
                    File.Delete(templatePath);
                if (Directory.Exists(testThemeDir))
                    Directory.Delete(testThemeDir);
            }
        }
    }
}