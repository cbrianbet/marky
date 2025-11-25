using System.Net;
using System.Text;
using Marky;
using Marky.Tests.TestHelpers;
using Xunit;

namespace Marky.Tests
{
    public class LivePreviewTests
    {
        [Fact]
        public async Task PreviewServer_ShouldServeStaticFile()
        {
            // Arrange
            var tempDir = Path.Combine(Path.GetTempPath(), "MarkyTestStatic_" + Guid.NewGuid());
            Directory.CreateDirectory(tempDir);
            var filePath = Path.Combine(tempDir, "test.html");
            await File.WriteAllTextAsync(filePath, "<html><body><h1>Hello World</h1></body></html>");

            var port = 9000 + Random.Shared.Next(1, 1000);
            using var server = new PreviewServer(port, tempDir);
            // Set empty html to enable static mode
            server.UpdateHtml(string.Empty); 

            var cts = new CancellationTokenSource();
            var serverTask = server.StartAsync(cts.Token);

            try
            {
                // Act
                using var client = new HttpClient();
                // Give server a moment to start
                await Task.Delay(100);
                var response = await client.GetAsync($"http://localhost:{port}/test.html");

                // Assert
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var content = await response.Content.ReadAsStringAsync();
                Assert.Equal("<html><body><h1>Hello World</h1></body></html>", content);
            }
            finally
            {
                cts.Cancel();
                try { await serverTask; } catch { }
                Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public void SiteBuilder_ShouldInjectLiveReloadScript()
        {
            // Arrange
            var tempInputDir = Path.Combine(Path.GetTempPath(), "MarkyTestInput_" + Guid.NewGuid());
            var tempOutputDir = Path.Combine(Path.GetTempPath(), "MarkyTestOutput_" + Guid.NewGuid());
            Directory.CreateDirectory(tempInputDir);
            var mdFile = Path.Combine(tempInputDir, "index.md");
            File.WriteAllText(mdFile, "# Index");

            var builder = new SiteBuilder(tempInputDir, tempOutputDir, null, false, false);

            // Act
            builder.Build(enableLiveReload: true);

            // Assert
            var outFile = Path.Combine(tempOutputDir, "index.html");
            var content = File.ReadAllText(outFile);
            Assert.Contains("/live-reload", content);
            Assert.Contains("new EventSource", content);

            // Cleanup
            Directory.Delete(tempInputDir, true);
            Directory.Delete(tempOutputDir, true);
        }

        [Fact]
        public void SiteBuilder_ShouldNotInjectLiveReloadScript_WhenDisabled()
        {
            // Arrange
            var tempInputDir = Path.Combine(Path.GetTempPath(), "MarkyTestInput_" + Guid.NewGuid());
            var tempOutputDir = Path.Combine(Path.GetTempPath(), "MarkyTestOutput_" + Guid.NewGuid());
            Directory.CreateDirectory(tempInputDir);
            var mdFile = Path.Combine(tempInputDir, "index.md");
            File.WriteAllText(mdFile, "# Index");

            var builder = new SiteBuilder(tempInputDir, tempOutputDir, null, false, false);

            // Act
            builder.Build(enableLiveReload: false);

            // Assert
            var outFile = Path.Combine(tempOutputDir, "index.html");
            var content = File.ReadAllText(outFile);
            Assert.DoesNotContain("/live-reload", content);

            // Cleanup
            Directory.Delete(tempInputDir, true);
            Directory.Delete(tempOutputDir, true);
        }

        [Fact]
        public async Task LiveReloadEndpoint_ShouldAcceptSSEConnections()
        {
            // Arrange
            var tempDir = Path.Combine(Path.GetTempPath(), "MarkyTestSSE_" + Guid.NewGuid());
            Directory.CreateDirectory(tempDir);
            var port = 9000 + Random.Shared.Next(1, 1000);
            using var server = new PreviewServer(port, tempDir);
            server.UpdateHtml(string.Empty);

            var cts = new CancellationTokenSource();
            var serverTask = server.StartAsync(cts.Token);

            try
            {
                // Act - Connect to SSE endpoint
                await Task.Delay(100); // Let server start
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(3);
                var request = new HttpRequestMessage(HttpMethod.Get, $"http://localhost:{port}/live-reload");
                
                var responseTask = client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                await Task.Delay(100); // Give it time to connect
                
                // Assert - Should get a successful connection with proper headers
                var response = await responseTask;
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
            }
            finally
            {
                cts.Cancel();
                try { await serverTask; } catch { }
                Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public async Task NotifyReload_ShouldSendReloadMessageToConnectedClients()
        {
            // Arrange
            var tempDir = Path.Combine(Path.GetTempPath(), "MarkyTestNotify_" + Guid.NewGuid());
            Directory.CreateDirectory(tempDir);
            var port = 9000 + Random.Shared.Next(1, 1000);
            using var server = new PreviewServer(port, tempDir);
            server.UpdateHtml(string.Empty);

            var cts = new CancellationTokenSource();
            var serverTask = server.StartAsync(cts.Token);

            try
            {
                // Connect a client to the SSE endpoint
                await Task.Delay(200); // Let server start (increased for slower systems)
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(10);
                
                var request = new HttpRequestMessage(HttpMethod.Get, $"http://localhost:{port}/live-reload");
                var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                var stream = await response.Content.ReadAsStreamAsync();
                
                // Read the initial connection message
                var buffer = new byte[1024];
                var initialRead = await stream.ReadAsync(buffer, 0, buffer.Length, cts.Token);
                Assert.True(initialRead > 0); // Should get ": connected\n\n"
                
                // Small delay to ensure connection is fully established
                await Task.Delay(50);
                
                // Act - Trigger a reload notification
                server.NotifyReload();
                
                // Assert - Client should receive the reload message
                // Use a timeout task that we can check explicitly
                using var readCts = new CancellationTokenSource();
                readCts.CancelAfter(5000); // 5 second timeout for cross-platform reliability
                
                var readTask = stream.ReadAsync(buffer, 0, buffer.Length, readCts.Token);
                var timeoutTask = Task.Delay(5000);
                var completedTask = await Task.WhenAny(readTask, timeoutTask);
                
                // Check if we timed out
                Assert.NotSame(timeoutTask, completedTask); // Should not be the timeout task
                Assert.True(readTask.IsCompleted, "Read task should have completed");
                
                var bytesRead = await readTask;
                Assert.True(bytesRead > 0, "Should have received data from the server");
                
                var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                Assert.Contains("data: reload", message);
            }
            finally
            {
                cts.Cancel();
                try { await serverTask; } catch { }
                Directory.Delete(tempDir, true);
            }
        }

        [Fact]
        public async Task WatchMode_Directory_ShouldRebuildOnFileChange()
        {
            // Arrange
            var tempInputDir = Path.Combine(Path.GetTempPath(), "MarkyWatchInput_" + Guid.NewGuid());
            var tempOutputDir = Path.Combine(Path.GetTempPath(), "MarkyWatchOutput_" + Guid.NewGuid());
            Directory.CreateDirectory(tempInputDir);
            
            var mdFile = Path.Combine(tempInputDir, "index.md");
            await FileTestHelper.WriteAllTextAsync(mdFile, "# Initial Content");

            var builder = new SiteBuilder(tempInputDir, tempOutputDir, null, false, false);
            
            // Initial build
            builder.Build(enableLiveReload: false);
            var outputFile = Path.Combine(tempOutputDir, "index.html");
            var initialOutput = await FileTestHelper.ReadAllTextAsync(outputFile);
            Assert.Contains("<h1 id=\"initial-content\">Initial Content</h1>", initialOutput);

            // Set up FileSystemWatcher (mimicking what Program.cs does)
            using var watcher = new FileSystemWatcher(tempInputDir);
            watcher.IncludeSubdirectories = true;
            watcher.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName;
            watcher.Filter = "*.*";

            var rebuildTriggered = new TaskCompletionSource<bool>();
            FileSystemEventHandler handler = (sender, e) =>
            {
                try
                {
                    Thread.Sleep(100); // Debounce
                    builder.Build(enableLiveReload: false);
                    rebuildTriggered.TrySetResult(true);
                }
                catch (Exception ex)
                {
                    rebuildTriggered.TrySetException(ex);
                }
            };

            watcher.Changed += handler;
            watcher.EnableRaisingEvents = true;

            try
            {
                // Act - Modify the markdown file
                await Task.Delay(100); // Let watcher initialize
                await FileTestHelper.WriteAllTextAsync(mdFile, "# Updated Content");

                // Assert - Wait for rebuild to be triggered
                var rebuildCompleted = await Task.WhenAny(rebuildTriggered.Task, Task.Delay(5000));
                Assert.Equal(rebuildTriggered.Task, rebuildCompleted); // Should complete before timeout
                Assert.True(await rebuildTriggered.Task);

                // Verify the output was actually rebuilt
                var updatedOutput = await FileTestHelper.ReadAllTextAsync(outputFile);
                Assert.Contains("<h1 id=\"updated-content\">Updated Content</h1>", updatedOutput);
                Assert.DoesNotContain("Initial Content", updatedOutput);
            }
            finally
            {
                watcher.EnableRaisingEvents = false;
                Directory.Delete(tempInputDir, true);
                Directory.Delete(tempOutputDir, true);
            }
        }

        [Fact]
        public async Task WatchMode_WithServe_ShouldRebuildAndNotifyClients()
        {
            // Arrange
            var tempInputDir = Path.Combine(Path.GetTempPath(), "MarkyWatchServe_" + Guid.NewGuid());
            var tempOutputDir = Path.Combine(Path.GetTempPath(), "MarkyWatchServeOutput_" + Guid.NewGuid());
            Directory.CreateDirectory(tempInputDir);
            
            var mdFile = Path.Combine(tempInputDir, "index.md");
            await File.WriteAllTextAsync(mdFile, "# Initial Content");

            var builder = new SiteBuilder(tempInputDir, tempOutputDir, null, false, false);
            builder.Build(enableLiveReload: true);

            var port = 9000 + Random.Shared.Next(1, 1000);
            using var server = new PreviewServer(port, tempOutputDir);
            server.UpdateHtml(string.Empty);

            var cts = new CancellationTokenSource();
            var serverTask = server.StartAsync(cts.Token);

            try
            {
                // Connect a client to SSE
                await Task.Delay(100);
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(10);
                
                var request = new HttpRequestMessage(HttpMethod.Get, $"http://localhost:{port}/live-reload");
                var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                var stream = await response.Content.ReadAsStreamAsync();

                // Set up FileSystemWatcher
                using var watcher = new FileSystemWatcher(tempInputDir);
                watcher.IncludeSubdirectories = true;
                watcher.NotifyFilter = NotifyFilters.LastWrite;
                watcher.Filter = "*.md";

                var reloadNotificationReceived = new TaskCompletionSource<bool>();
                FileSystemEventHandler handler = (sender, e) =>
                {
                    try
                    {
                        Thread.Sleep(100);
                        builder.Build(enableLiveReload: true);
                        server.NotifyReload();
                    }
                    catch { }
                };

                watcher.Changed += handler;
                watcher.EnableRaisingEvents = true;

                // Start reading from SSE stream
                var readTask = Task.Run(async () =>
                {
                    var buffer = new byte[1024];
                    // Read initial connection message
                    await stream.ReadAsync(buffer, 0, buffer.Length);
                    
                    // Now read for reload message
                    var bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    if (bytesRead > 0)
                    {
                        var message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        if (message.Contains("data: reload"))
                        {
                            reloadNotificationReceived.TrySetResult(true);
                        }
                    }
                });

                // Act - Modify the file
                await Task.Delay(200); // Give watcher time to initialize
                await File.WriteAllTextAsync(mdFile, "# Modified Content");

                // Assert - Should receive reload notification
                var completed = await Task.WhenAny(reloadNotificationReceived.Task, Task.Delay(5000));
                Assert.Equal(reloadNotificationReceived.Task, completed);
                Assert.True(await reloadNotificationReceived.Task);

                // Verify output was rebuilt
                var outputFile = Path.Combine(tempOutputDir, "index.html");
                var updatedOutput = await File.ReadAllTextAsync(outputFile);
                Assert.Contains("<h1 id=\"modified-content\">Modified Content</h1>", updatedOutput);
            }
            finally
            {
                cts.Cancel();
                try { await serverTask; } catch { }
                Directory.Delete(tempInputDir, true);
                Directory.Delete(tempOutputDir, true);
            }
        }
    }
}
