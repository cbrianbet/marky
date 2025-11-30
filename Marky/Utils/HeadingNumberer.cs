namespace Marky.Utils;

/// <summary>
/// Generates automatic hierarchical numbering for headings (e.g., 1, 1.1, 1.1.1).
/// Supports configurable start level and maximum depth.
/// </summary>
public class HeadingNumberer
{
    private readonly int[] _counters = new int[7]; // Index 0 unused, 1-6 for h1-h6
    private readonly int _startLevel;
    private readonly int _maxDepth;
    private readonly string _format;

    /// <summary>
    /// Initializes a new HeadingNumberer.
    /// </summary>
    /// <param name="startLevel">The heading level to start numbering from (1-6). Default is 1.</param>
    /// <param name="maxDepth">Maximum depth of numbering (e.g., 3 means up to x.x.x). Default is 6.</param>
    /// <param name="format">Format string for the number. Use {0} for the number. Default is "{0}. "</param>
    public HeadingNumberer(int startLevel = 1, int maxDepth = 6, string? format = null)
    {
        _startLevel = Math.Clamp(startLevel, 1, 6);
        _maxDepth = Math.Clamp(maxDepth, 1, 6);
        _format = format ?? "{0}. ";
        Reset();
    }

    /// <summary>
    /// Resets all counters to zero.
    /// </summary>
    public void Reset()
    {
        Array.Clear(_counters, 0, _counters.Length);
    }

    /// <summary>
    /// Gets the formatted number prefix for a heading at the specified level.
    /// Returns null if the level is below the start level.
    /// </summary>
    /// <param name="level">The heading level (1-6).</param>
    /// <returns>The formatted number prefix, or null if level is below start level.</returns>
    public string? GetNumber(int level)
    {
        if (level < 1 || level > 6)
            return null;

        if (level < _startLevel)
            return null;

        // Increment counter for this level
        _counters[level]++;

        // Reset all deeper levels
        for (int i = level + 1; i <= 6; i++)
        {
            _counters[i] = 0;
        }

        // Build the hierarchical number
        var parts = new List<int>();
        for (int i = _startLevel; i <= level; i++)
        {
            // Calculate effective depth
            int depth = i - _startLevel + 1;
            if (depth > _maxDepth)
                break;

            parts.Add(_counters[i]);
        }

        if (parts.Count == 0)
            return null;

        var numberString = string.Join(".", parts);
        return string.Format(_format, numberString);
    }

    /// <summary>
    /// Gets the raw number parts for a heading at the specified level.
    /// Useful for generating custom formats.
    /// </summary>
    /// <param name="level">The heading level (1-6).</param>
    /// <returns>Array of number parts, or empty array if level is below start level.</returns>
    public int[] GetNumberParts(int level)
    {
        if (level < 1 || level > 6 || level < _startLevel)
            return Array.Empty<int>();

        var parts = new List<int>();
        for (int i = _startLevel; i <= level; i++)
        {
            int depth = i - _startLevel + 1;
            if (depth > _maxDepth)
                break;

            parts.Add(_counters[i]);
        }

        return parts.ToArray();
    }

    /// <summary>
    /// Peeks at what the next number would be without advancing counters.
    /// </summary>
    /// <param name="level">The heading level (1-6).</param>
    /// <returns>The formatted number that would be generated, or null.</returns>
    public string? PeekNextNumber(int level)
    {
        if (level < 1 || level > 6 || level < _startLevel)
            return null;

        // Simulate the increment
        var simulatedCounters = (int[])_counters.Clone();
        simulatedCounters[level]++;

        // Reset deeper levels in simulation
        for (int i = level + 1; i <= 6; i++)
        {
            simulatedCounters[i] = 0;
        }

        var parts = new List<int>();
        for (int i = _startLevel; i <= level; i++)
        {
            int depth = i - _startLevel + 1;
            if (depth > _maxDepth)
                break;

            parts.Add(simulatedCounters[i]);
        }

        if (parts.Count == 0)
            return null;

        var numberString = string.Join(".", parts);
        return string.Format(_format, numberString);
    }
}

