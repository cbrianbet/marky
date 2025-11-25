using Marky;
using Xunit;

namespace Marky.Tests.RuleTests
{
    public class KeyboardRuleTests
    {
        private readonly KeyboardRule _rule = new KeyboardRule();

        [Fact]
        public void Apply_ConvertsSingleKey()
        {
            var input = "Press ++Enter++ to continue";
            var result = _rule.Apply(input);
            Assert.Equal("Press <kbd>Enter</kbd> to continue", result);
        }

        [Fact]
        public void Apply_ConvertsKeyCombination()
        {
            var input = "Use ++Ctrl+S++ to save";
            var result = _rule.Apply(input);
            Assert.Equal("Use <kbd>Ctrl+S</kbd> to save", result);
        }

        [Fact]
        public void Apply_ConvertsMultipleKeys()
        {
            var input = "Press ++A++ or ++B++ to select";
            var result = _rule.Apply(input);
            Assert.Equal("Press <kbd>A</kbd> or <kbd>B</kbd> to select", result);
        }

        [Fact]
        public void Apply_HandlesSpecialCharacters()
        {
            var input = "Use ++Ctrl+Shift+Tab++ to switch";
            var result = _rule.Apply(input);
            Assert.Equal("Use <kbd>Ctrl+Shift+Tab</kbd> to switch", result);
        }

        [Fact]
        public void Apply_IgnoresEmptyMarkers()
        {
            var input = "Empty ++++ markers";
            var result = _rule.Apply(input);
            Assert.Equal("Empty ++++ markers", result);
        }

        [Fact]
        public void Apply_EscapesHtmlInContent()
        {
            var input = "Press ++Ctrl+<Esc>++ to cancel";
            var result = _rule.Apply(input);
            Assert.Equal("Press <kbd>Ctrl+&lt;Esc&gt;</kbd> to cancel", result);
        }

        [Fact]
        public void Apply_PreservesWhitespaceInContent()
        {
            var input = "Press ++Ctrl + Space++ to trigger";
            var result = _rule.Apply(input);
            Assert.Equal("Press <kbd>Ctrl + Space</kbd> to trigger", result);
        }

        [Fact]
        public void ContainsKeyboardShortcut_DetectsCorrectly()
        {
            Assert.True(KeyboardRule.ContainsKeyboardShortcut("Press ++Enter++"));
            Assert.True(KeyboardRule.ContainsKeyboardShortcut("++Ctrl+C++"));
            Assert.False(KeyboardRule.ContainsKeyboardShortcut("No shortcuts here"));
            Assert.False(KeyboardRule.ContainsKeyboardShortcut(""));
            Assert.False(KeyboardRule.ContainsKeyboardShortcut(null));
        }

        // Complex edge cases
        [Fact]
        public void Apply_HandlesMultipleComplexShortcuts()
        {
            var input = "Use ++Ctrl+Shift+Esc++ for task manager or ++Alt+F4++ to close";
            var result = _rule.Apply(input);
            Assert.Equal("Use <kbd>Ctrl+Shift+Esc</kbd> for task manager or <kbd>Alt+F4</kbd> to close", result);
        }

        [Fact]
        public void Apply_HandlesKeyboardAtLineStartAndEnd()
        {
            var input = "++Home++Scroll to top++End++";
            var result = _rule.Apply(input);
            Assert.Equal("<kbd>Home</kbd>Scroll to top<kbd>End</kbd>", result);
        }

        [Fact]
        public void Apply_HandlesMixedCaseAndSymbols()
        {
            var input = "Use ++Cmd+Option+Delete++ on Mac";
            var result = _rule.Apply(input);
            Assert.Equal("Use <kbd>Cmd+Option+Delete</kbd> on Mac", result);
        }

        [Fact]
        public void Apply_HandlesFunctionKeys()
        {
            var input = "Press ++F11++ for fullscreen or ++F1++ for help";
            var result = _rule.Apply(input);
            Assert.Equal("Press <kbd>F11</kbd> for fullscreen or <kbd>F1</kbd> for help", result);
        }

        [Fact]
        public void Apply_HandlesNumericKeypad()
        {
            var input = "Use ++NumLock++ or ++Numpad+Plus++";
            var result = _rule.Apply(input);
            Assert.Equal("Use <kbd>NumLock</kbd> or <kbd>Numpad+Plus</kbd>", result);
        }
    }
}