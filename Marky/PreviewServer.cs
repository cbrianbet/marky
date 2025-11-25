using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Marky;

public class PreviewServer : IDisposable
{
    private readonly HttpListener _listener;
    private readonly string _rootDirectory;
    private string _currentHtml = "";
    private readonly List<HttpListenerContext> _sseClients = new();
    private readonly object _lock = new();

    public PreviewServer(int port, string rootDirectory)
    {
        _rootDirectory = rootDirectory;
        _listener = new HttpListener();
        _listener.Prefixes.Add($"http://localhost:{port}/");
    }

    public void UpdateHtml(string html)
    {
        // Inject script
        var script = @" 
<script>
    (function() {
        const evtSource = new EventSource('/live-reload');
        evtSource.onmessage = function(event) {
            if (event.data === 'reload') {
                window.location.reload();
            }
        };
        evtSource.onerror = function() {
            // Optional: handle reconnection logic if needed
        };
    })();
</script>";
        // Insert before </body>
        int bodyIndex = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        if (bodyIndex >= 0)
        {
            _currentHtml = html.Insert(bodyIndex, script);
        }
        else
        {
            _currentHtml = html + script;
        }

        NotifyClients();
    }

    private void NotifyClients()
    {
        lock (_lock)
        {
            var deadClients = new List<HttpListenerContext>();
            foreach (var context in _sseClients)
            {
                try
                {
                    var msg = Encoding.UTF8.GetBytes("data: reload\n\n");
                    context.Response.OutputStream.Write(msg, 0, msg.Length);
                    context.Response.OutputStream.Flush();
                }
                catch
                {
                    deadClients.Add(context);
                }
            }
            foreach (var dead in deadClients)
            {
                _sseClients.Remove(dead);
                try { dead.Response.Close(); } catch { }
            }
        }
    }

    public async Task StartAsync(CancellationToken token)
    {
        _listener.Start();
        Console.WriteLine($"Live preview running at {_listener.Prefixes.First()}");

        using var registration = token.Register(() => 
        {
            try { _listener.Stop(); } catch { }
        });

        try
        {
            while (!token.IsCancellationRequested)
            {
                var context = await _listener.GetContextAsync();
                _ = HandleRequestAsync(context);
            }
        }
        catch (HttpListenerException)
        {
            // Stopped
        }
        catch (ObjectDisposedException)
        {
            // Stopped
        }
    }

    private async Task HandleRequestAsync(HttpListenerContext context)
    {
        try
        {
            var path = context.Request.Url?.AbsolutePath ?? "/";

            if (path == "/live-reload")
            {
                context.Response.ContentType = "text/event-stream";
                context.Response.Headers.Add("Cache-Control", "no-cache");
                context.Response.Headers.Add("Connection", "keep-alive");
                // Important: Allow CORS if needed, though for localhost it's usually fine.
                context.Response.Headers.Add("Access-Control-Allow-Origin", "*");

                // Send initial comment to establish the connection
                var initialMsg = Encoding.UTF8.GetBytes(": connected\n\n");
                await context.Response.OutputStream.WriteAsync(initialMsg, 0, initialMsg.Length);
                await context.Response.OutputStream.FlushAsync();

                lock (_lock)
                {
                    _sseClients.Add(context);
                }
                // Do NOT close the response here; it stays open for SSE
                return;
            }

            if (path == "/" || path == "/index.html")
            {
                // If we have in-memory HTML (single file mode), serve it.
                if (!string.IsNullOrEmpty(_currentHtml))
                {
                    var buffer = Encoding.UTF8.GetBytes(_currentHtml);
                    context.Response.ContentType = "text/html";
                    context.Response.ContentLength64 = buffer.Length;
                    await context.Response.OutputStream.WriteAsync(buffer, 0, buffer.Length);
                    context.Response.Close();
                    return;
                }
                
                // Fallback to static file serving for index.html
                path = "/index.html";
            }

            // Static files
            var filePath = Path.Combine(_rootDirectory, path.TrimStart('/'));
            // Prevent directory traversal
            if (!Path.GetFullPath(filePath).StartsWith(Path.GetFullPath(_rootDirectory), StringComparison.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = 403;
                context.Response.Close();
                return;
            }

            if (File.Exists(filePath))
            {
                var bytes = await File.ReadAllBytesAsync(filePath);
                string ext = Path.GetExtension(filePath).ToLowerInvariant();
                string contentType = ext switch
                {
                    ".html" => "text/html",
                    ".css" => "text/css",
                    ".js" => "application/javascript",
                    ".png" => "image/png",
                    ".jpg" => "image/jpeg",
                    ".jpeg" => "image/jpeg",
                    ".gif" => "image/gif",
                    ".svg" => "image/svg+xml",
                    ".ico" => "image/x-icon",
                    _ => "application/octet-stream"
                };
                context.Response.ContentType = contentType;
                context.Response.ContentLength64 = bytes.Length;
                await context.Response.OutputStream.WriteAsync(bytes, 0, bytes.Length);
                context.Response.Close();
                return;
            }

            context.Response.StatusCode = 404;
            context.Response.Close();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Request error: {ex.Message}");
            try { context.Response.Close(); } catch { }
        }
    }
    
    public void NotifyReload()
    {
        NotifyClients();
    }

    public void Dispose()
    {
        try { _listener.Stop(); } catch { }
        try { _listener.Close(); } catch { }
    }
}
