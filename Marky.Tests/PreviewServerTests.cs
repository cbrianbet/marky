using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Marky.Tests;

public class PreviewServerTests
{
    [Fact]
    public async Task Server_ShouldServeContent_AndInjectScript()
    {
        // Arrange
        var port = 9090;
        var cts = new CancellationTokenSource();
        var tempDir = Path.GetTempPath();
        using var server = new PreviewServer(port, tempDir);
        var content = "<html><body>Hello</body></html>";
        
        // Act
        server.UpdateHtml(content);
        var serverTask = server.StartAsync(cts.Token);

        using var client = new HttpClient();
        // Allow some time for the listener to start
        await Task.Delay(500);

        try
        {
            var response = await client.GetStringAsync($"http://localhost:{port}/");
            
            // Assert
            Assert.Contains("Hello", response);
            Assert.Contains("new EventSource('/live-reload')", response);
        }
        finally
        {
            cts.Cancel();
            try { await serverTask; } catch { }
        }
    }

    [Fact]
    public async Task Server_ShouldServeStaticFiles()
    {
        // Arrange
        var port = 9091;
        var cts = new CancellationTokenSource();
        var tempDir = Path.Combine(Path.GetTempPath(), "MarkyTest_" + Guid.NewGuid());
        Directory.CreateDirectory(tempDir);
        var cssFile = Path.Combine(tempDir, "style.css");
        await File.WriteAllTextAsync(cssFile, "body { color: red; }");

        using var server = new PreviewServer(port, tempDir);
        var serverTask = server.StartAsync(cts.Token);

        using var client = new HttpClient();
        await Task.Delay(500);

        try
        {
            // Act
            var cssContent = await client.GetStringAsync($"http://localhost:{port}/style.css");
            
            // Assert
            Assert.Equal("body { color: red; }", cssContent);
        }
        finally
        {
            cts.Cancel();
            try { await serverTask; } catch { }
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }
    
    [Fact]
    public async Task Server_ShouldUpdateContent()
    {
        // Arrange
        var port = 9092;
        var cts = new CancellationTokenSource();
        var tempDir = Path.GetTempPath();
        using var server = new PreviewServer(port, tempDir);
        var initialContent = "<html><body>Initial</body></html>";
        var updatedContent = "<html><body>Updated</body></html>";
        
        server.UpdateHtml(initialContent);
        var serverTask = server.StartAsync(cts.Token);

        using var client = new HttpClient();
        await Task.Delay(500);

        try
        {
            // Act 1
            var response1 = await client.GetStringAsync($"http://localhost:{port}/");
            Assert.Contains("Initial", response1);

            // Act 2
            server.UpdateHtml(updatedContent);
            var response2 = await client.GetStringAsync($"http://localhost:{port}/");

            // Assert
            Assert.Contains("Updated", response2);
        }
        finally
        {
            cts.Cancel();
            try { await serverTask; } catch { }
        }
    }
}
