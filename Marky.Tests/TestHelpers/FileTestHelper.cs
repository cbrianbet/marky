namespace Marky.Tests.TestHelpers
{
    public static class FileTestHelper
    {
        public static async Task<string> ReadAllTextAsync(string fullPath)
        {
            using var stream = new FileStream(
                fullPath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.ReadWrite,
                bufferSize: 4096,
                options: FileOptions.Asynchronous);

            using var reader = new StreamReader(stream);
            return await reader.ReadToEndAsync().ConfigureAwait(false);
        }

        public static async Task WriteAllTextAsync(string path, string content)
        {
            using var stream = new FileStream(
                path,
                FileMode.Create,
                FileAccess.Write,
                FileShare.ReadWrite, 
                bufferSize: 4096,
                useAsync: true);

            using var writer = new StreamWriter(stream);
            await writer.WriteAsync(content);
            await writer.FlushAsync();
        }
    }
}