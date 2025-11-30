using Marky.Rules;
using Xunit;

namespace Marky.Tests.RuleTests;

public class EmojiRuleTests
{
    private readonly EmojiRule _rule = new();

    [Theory]
    [InlineData("Hello :smile:!", "Hello 😄!")]
    [InlineData("I am :laughing: so hard.", "I am 😆 so hard.")]
    [InlineData("Love this :heart: project.", "Love this ❤️ project.")]
    [InlineData("It's a :tada: party!", "It's a 🎉 party!")]
    [InlineData("Thumbs :+1: for that.", "Thumbs 👍 for that.")]
    [InlineData("Thumbs :-1: for that.", "Thumbs 👎 for that.")]
    [InlineData("What are you :thinking: about?", "What are you 🤔 about?")]
    [InlineData("To the :rocket:!", "To the 🚀!")]
    [InlineData("You are a :star:.", "You are a ⭐.")]
    [InlineData("Lightning :zap: fast!", "Lightning ⚡ fast!")]
    [InlineData("Multiple :smile: and :heart: emojis.", "Multiple 😄 and ❤️ emojis.")]
    [InlineData("No emoji here.", "No emoji here.")]
    [InlineData("Invalid :emoji: shortcode.", "Invalid :emoji: shortcode.")]
    [InlineData(@"\:smile:", @":smile:")]
    [InlineData("Text with :unknown_emoji: and :smile:.", "Text with :unknown_emoji: and 😄.")]
    [InlineData("An emoji with numbers :100:.", "An emoji with numbers 💯.")]
    [InlineData("An emoji with underscores :heavy_check_mark:.", "An emoji with underscores ✔️.")]
    [InlineData("Adjacent emojis: :smile::heart::rocket:", "Adjacent emojis: 😄❤️🚀")]
    [InlineData("Punctuation immediately after: :smile:, right?", "Punctuation immediately after: 😄, right?")]
    public void EmojiRule_ShouldConvertKnownShortcodes(string markdown, string expected)
    {
        var result = _rule.Apply(markdown);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void EmojiRule_ShouldNotConvertPartialShortcodes()
    {
        var markdown = "This is a partial :smi: shortcode.";
        var expected = "This is a partial :smi: shortcode.";
        var result = _rule.Apply(markdown);
        Assert.Equal(expected, result);
    }

    [Fact]
    public void EmojiRule_ShouldHandleShortcodesAdjacentToOtherMarkdown()
    {
        var markdown = "**Bold text with :heart:** and *italic :smile:*.";
        var expected = "**Bold text with ❤️** and *italic 😄*.";
        var result = _rule.Apply(markdown);
        Assert.Equal(expected, result);
    }
    
    [Fact]
    public void Replaces_GithubStyle_PlusOne()
    {
        var input = "Nice work :+1:!";
        var outp = _rule.Apply(input);
        Assert.Contains("👍", outp);
        Assert.DoesNotContain(":+1:", outp);
    }

    [Fact]
    public void Replaces_NamedShortcode_Tada()
    {
        var input = "Party time :tada: Congrats";
        var outp = _rule.Apply(input);
        Assert.Contains("🎉", outp);
        Assert.DoesNotContain(":tada:", outp);
    }

    [Fact]
    public void MultipleShortcodes_AreAllReplaced()
    {
        var input = "Celebrate :tada::+1:";
        var outp = _rule.Apply(input);
        Assert.Contains("🎉", outp);
        Assert.Contains("👍", outp);
    }

    [Fact]
    public void EscapedShortcode_IsLeftAsLiteralAfterUnescapeRule()
    {
        var input = @"This should show a literal \:heart: and not an emoji";
        var outp = _rule.Apply(input);
        Assert.DoesNotContain("❤️", outp);
        // Either the backslash is removed or not; assert that the literal sequence ":heart:" is present (after unescape)
        Assert.Contains(":heart:", outp);
    }

    [Fact]
    public void InlineCodeSpan_IsNotConverted()
    {
        var input = "Code: `:tada:` should stay, but outside :tada: becomes emoji";
        var outp = _rule.Apply(input);
        // Inline code span remains verbatim
        Assert.Contains("`:tada:`", outp);
        // The outside shortcode should be converted
        Assert.Contains("🎉", outp);
    }

    [Fact]
    public void Shortcode_Matching_IsCaseInsensitive()
    {
        var input = "Uppercase :TADA: should also work";
        var outp = _rule.Apply(input);
        Assert.Contains("🎉", outp);
    }

    [Fact]
    public void NonexistentShortcode_IsLeftAlone()
    {
        var input = "Unknown :not_an_emoji: remains text";
        var outp = _rule.Apply(input);
        Assert.Contains(":not_an_emoji:", outp);
    }

    [Fact]
    public void AdjacentShortcodes_DoNotInterfere()
    {
        var input = ":tada::smile::+1:";
        var outp = _rule.Apply(input);
        Assert.Equal("🎉😄👍", outp);
    }

    [Fact]
    public void FencedLikeBlock_WithInlineShortcode_InsideBackticks_NotConvertedByRule()
    {
        var input = "```\n:tada:\n```";
        var outp = _rule.Apply(input);
        // Rule should not convert inside code span areas; exact behavior may depend on pipeline.
        Assert.DoesNotContain("🎉", outp);
        Assert.Contains(":tada:", outp);
    }
    
    [Fact]
    public void DoesNotConvert_WhenEmbeddedInsideWord()
    {
        // shortcode is inside a word (letters immediately on both sides) -> do NOT convert
        var input = "pre:smile:post";
        var output = _rule.Apply(input);
        Assert.Equal(input, output);
    }

    [Fact]
    public void DoesNotConvert_WhenEmbeddedAdjacentToAlphanumeric()
    {
        // shortcode adjacent to alphanumeric on the left -> do NOT convert
        var inputLeft = "a:smile:";
        var outputLeft = _rule.Apply(inputLeft);
        Assert.Equal(inputLeft, outputLeft);

        // shortcode adjacent to alphanumeric on the right -> do NOT convert
        var inputRight = ":smile:b";
        var outputRight = _rule.Apply(inputRight);
        Assert.Equal(inputRight, outputRight);

        // both sides alphanumeric -> do NOT convert
        var inputBoth = "a:smile:b";
        var outputBoth = _rule.Apply(inputBoth);
        Assert.Equal(inputBoth, outputBoth);
    }

    [Fact]
    public void Converts_WhenBoundedByWhitespaceOrPunctuation()
    {
        // whitespace on both sides -> convert
        var input1 = "Hello :smile: world";
        var out1 = _rule.Apply(input1);
        Assert.Contains("😄", out1);

        // punctuation boundaries also convert
        var input2 = "Wow,:smile:!";
        var out2 = _rule.Apply(input2);
        Assert.Contains("😄", out2);

        // start-of-line and end-of-line
        var input3 = ":smile:";
        var out3 = _rule.Apply(input3);
        Assert.Equal("😄", out3);
    }

    [Fact]
    public void DoesNotConvert_InsideUrlLikeToken()
    {
        // shortcodes that are part of a URL-like token should not be converted
        var input = "Visit http://example.com/path:smile:/end for info";
        var output = _rule.Apply(input);
        Assert.Equal(input, output);
    }
}
