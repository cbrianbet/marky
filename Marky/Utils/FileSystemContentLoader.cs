namespace Marky.Utils;

public class FileSystemContentLoader : IContentLoader
{
    public string ReadAllText(string path)
    {
        return File.ReadAllText(path);
    }

    public bool Exists(string path)
    {
        return File.Exists(path);
    }
}
