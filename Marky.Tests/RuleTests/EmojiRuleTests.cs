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
    [InlineData(@"\:smile:", @"\😄")]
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
}
