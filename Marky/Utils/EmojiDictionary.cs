namespace Marky.Utils;

/// <summary>
/// Small, curated dictionary of common GitHub/Slack-style emoji shortcodes mapped to Unicode emoji.
/// Keys are stored lower-cased to allow case-insensitive lookups.
/// Add more shortcodes as needed.
/// </summary>
public static class EmojiDictionary
{
    private static readonly Dictionary<string, string> _map;

    static EmojiDictionary()
    {
        _map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            // Common GitHub/Slack shortcodes
            { ":+1:", "👍" },
            { ":-1:", "👎" },
            { ":heart:", "❤️" },
            { ":smile:", "😄" },
            { ":tada:", "🎉" },
            { ":rocket:", "🚀" },
            { ":white_check_mark:", "✅" },
            { ":thumbsup:", "👍" },
            { ":thumbsdown:", "👎" },
            { ":eyes:", "👀" },
            { ":fire:", "🔥" },
            { ":star:", "⭐" },
            { ":zzz:", "💤" },
            { ":checkered_flag:", "🏁" },
            { ":100:", "💯" },
            { ":clap:", "👏" },
            { ":sparkles:", "✨" },
            { ":bug:", "🐛" },
            { ":warning:", "⚠️" },
            { ":zap:", "⚡" },
            { ":thinking:", "🤔" },
            { ":laughing:", "😆" },
            { ":confetti_ball:", "🎊" },
            
        };
    }

    /// <summary>
    /// Try to get the emoji for a given shortcode (e.g. ":+1:" or ":tada:").
    /// Lookup is case-insensitive.
    /// </summary>
    public static bool TryGetEmoji(string shortcode, out string? emoji)
    {
        if (shortcode == null)
        {
            emoji = string.Empty;
            return false;
        }

        return _map.TryGetValue(shortcode, out emoji);
    }

    /// <summary>
    /// Expose read-only view if needed by external code.
    /// </summary>
    public static IReadOnlyDictionary<string, string> Shortcodes => _map;
}