using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Marky;
using Xunit;

namespace Marky.Tests;

public class WatcherTests
{
    [Fact]
    public async Task WatchMode_ShouldRecompile_WhenFileChanges()
    {
        // Arrange
        var inputFile = Path.GetTempFileName();
        var outputFile = Path.ChangeExtension(inputFile, ".html");
        var initialContent = "# Hello";
        var updatedContent = "# Hello World";
        await File.WriteAllTextAsync(inputFile, initialContent);

        var args = new[] { inputFile, "--watch", "--output", outputFile };
        var cts = new CancellationTokenSource();
        
        // Act & Assert
        var programTask = Task.Run(() => Program.RunAsync(args, cts.Token), cts.Token);

        // Give the watcher time to start up and perform the initial compilation
        await Task.Delay(2000);
        var initialOutput = await File.ReadAllTextAsync(outputFile);
        Assert.Contains("<h1 id=\"hello\">Hello</h1>", initialOutput);

        // Act: Modify the file
        await File.WriteAllTextAsync(inputFile, updatedContent);

        // Assert: Check for recompilation
        await Task.Delay(2000); // Give the watcher time to detect the change and recompile
        var updatedOutput = await File.ReadAllTextAsync(outputFile);
        Assert.Contains("<h1 id=\"hello-world\">Hello World</h1>", updatedOutput);

        // Cleanup
        cts.Cancel();
        try
        {
            await programTask;
        }
        catch (TaskCanceledException)
        {
            // Expected
        }
        finally
        {
            File.Delete(inputFile);
            File.Delete(outputFile);
        }
    }
}
