using System.Text;

public static class SafeFileIO
{
    public static string[] ReadAllLines(string path, int maxAttempts = 5, int delayMs = 50)
    {
        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var stream = new FileStream(
                    path,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.ReadWrite); 

                using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
                var lines = new List<string>();

                string? line;
                while ((line = reader.ReadLine()) is not null)
                {
                    lines.Add(line);
                }

                return lines.ToArray();
            }
            catch (IOException) when (attempt < maxAttempts)
            {
                Thread.Sleep(delayMs);
            }
        }

        using var finalStream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.ReadWrite);

        using var finalReader = new StreamReader(finalStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var finalLines = new List<string>();
        string? finalLine;
        while ((finalLine = finalReader.ReadLine()) is not null)
        {
            finalLines.Add(finalLine);
        }

        return finalLines.ToArray();
    }
}