namespace Marky.Utils;

public static class ReadingTimeEstimator
{
    public static ReadingTime Estimate(int wordCount, int wpm)
    {
        if (wordCount <= 0)
        {
            return new ReadingTime
            {
                WordCount = 0,
                Minutes = 0,
                Text = "0 min read"
            };
        }

        var minutes = (int)Math.Ceiling((double)wordCount / Math.Max(1, wpm));
        var text = minutes == 1 ? "1 min read" : $"{minutes} min read";

        return new ReadingTime
        {
            WordCount = wordCount,
            Minutes = minutes,
            Text = text
        };
    }
}

public class ReadingTime
{
    public int WordCount { get; set; }
    public int Minutes { get; set; }
    public required string Text { get; set; }
    
}