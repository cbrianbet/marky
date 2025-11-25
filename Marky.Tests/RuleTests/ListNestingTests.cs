using Marky;
using Xunit;

namespace Marky.Tests.RuleTests
{
    public class ListNestingTests
    {
        private readonly MarkdownConverter _converter = new();

        [Fact]
        public void Convert_ShouldHandleMultiLineListItem()
        {
            var markdown = "- Item 1\n  Continued text for Item 1\n- Item 2";
            
            var actual = _converter.Convert(markdown);
            Assert.Contains("Item 1\nContinued text for Item 1", actual);
            Assert.DoesNotContain("</ul>\n<p>", actual); 
        }

        [Fact]
        public void Convert_ShouldHandleCodeBlockInsideList()
        {
            var markdown = "- Item 1\n\n  ```\n  code\n  ```\n- Item 2";
            // Expected: The code block is inside the first LI.
            
            var actual = _converter.Convert(markdown);
            
            // Check that the code block is parsed AS a code block (pre/code tags)
            Assert.Contains("<pre><code>", actual);
            
            Assert.Contains("code", actual);
        }
    }
}
