namespace Marky.Utils;

public interface IContentLoader
{
    string ReadAllText(string path);
    bool Exists(string path);
}
