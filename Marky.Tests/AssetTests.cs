using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Marky.Utils;
using Xunit;

namespace Marky.Tests
{
    public class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _handler;

        public MockHttpMessageHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return _handler(request);
        }
    }

    public class AssetTests : IDisposable
    {
        private readonly string _testOutputDir;
        private readonly string _testInputDir;
        private readonly string _testImageUrl = "https://images.pexels.com/photos/276267/pexels-photo-276267.jpeg?cs=srgb&dl=pexels-pixabay-276267.jpg&fm=jpg";

        public AssetTests()
        {
            _testOutputDir = Path.Combine(Path.GetTempPath(), "MarkyTests_" + Guid.NewGuid());
            _testInputDir = Path.Combine(Path.GetTempPath(), "MarkyTestsInput_" + Guid.NewGuid());
            Directory.CreateDirectory(_testOutputDir);
            Directory.CreateDirectory(_testInputDir);
        }

        public void Dispose()
        {
            if (Directory.Exists(_testOutputDir))
                Directory.Delete(_testOutputDir, true);
            if (Directory.Exists(_testInputDir))
                Directory.Delete(_testInputDir, true);
        }

        [Fact]
        public async Task AssetManager_DownloadAssetAsync_DownloadsAndSavesFile()
        {
            // Arrange
            var mockHandler = new MockHttpMessageHandler(request =>
            {
                var content = new ByteArrayContent(new byte[] { 0x01, 0x02, 0x03 });
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
            });

            var httpClient = new HttpClient(mockHandler);
            var manager = new AssetManager(_testOutputDir, _testInputDir, httpClient);

            // Act
            var result = await manager.DownloadAssetAsync(_testImageUrl);

            // Assert
            Assert.StartsWith("assets/", result);
            Assert.True(File.Exists(Path.Combine(_testOutputDir, result)));
        }

        [Fact]
        public async Task AssetManager_DownloadAssetAsync_ComplexUrl_ExtractsCorrectFilename()
        {
            // Arrange
            var mockHandler = new MockHttpMessageHandler(request =>
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[] { 0x01 }) });
            });

            var httpClient = new HttpClient(mockHandler);
            var manager = new AssetManager(_testOutputDir, _testInputDir, httpClient);

            // Act
            var result = await manager.DownloadAssetAsync(_testImageUrl);

            // Assert
            // URL: https://images.pexels.com/photos/276267/pexels-photo-276267.jpeg?cs=srgb&dl=pexels-pixabay-276267.jpg&fm=jpg
            // The LocalPath is /photos/276267/pexels-photo-276267.jpeg
            // So expected filename is pexels-photo-276267.jpeg
            Assert.Equal("assets/pexels-photo-276267.jpeg", result);
            Assert.True(File.Exists(Path.Combine(_testOutputDir, "assets", "pexels-photo-276267.jpeg")));
        }

        [Fact]
        public async Task AssetManager_DownloadAssetAsync_DuplicateUrl_CreatesUniqueFiles()
        {
            // Arrange
            var mockHandler = new MockHttpMessageHandler(request =>
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[] { 0x01 }) });
            });

            var httpClient = new HttpClient(mockHandler);
            var manager = new AssetManager(_testOutputDir, _testInputDir, httpClient);

            // Act
            var result1 = await manager.DownloadAssetAsync(_testImageUrl);
            var result2 = await manager.DownloadAssetAsync(_testImageUrl);

            // Assert
            Assert.Equal("assets/pexels-photo-276267.jpeg", result1);
            Assert.NotEqual(result1, result2);
            Assert.StartsWith("assets/pexels-photo-276267", result2);
            Assert.EndsWith(".jpeg", result2);
            Assert.True(File.Exists(Path.Combine(_testOutputDir, result1)));
            Assert.True(File.Exists(Path.Combine(_testOutputDir, result2)));
        }

        [Fact]
        public async Task AssetManager_GetBase64Async_ReturnsBase64String_Remote()
        {
            // Arrange
            var mockData = new byte[] { 0xDE, 0xAD, 0xBE, 0xEF };
            var mockHandler = new MockHttpMessageHandler(request =>
            {
                var content = new ByteArrayContent(mockData);
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
            });

            var httpClient = new HttpClient(mockHandler);
            var manager = new AssetManager(_testOutputDir, _testInputDir, httpClient);

            // Act
            var result = await manager.GetBase64Async(_testImageUrl);

            // Assert
            var expectedBase64 = Convert.ToBase64String(mockData);
            Assert.Equal($"data:image/jpeg;base64,{expectedBase64}", result);
        }

        [Fact]
        public async Task AssetManager_GetBase64Async_ReturnsBase64String_Local()
        {
            // Arrange
            var localFileName = "localimage.png";
            var localPath = Path.Combine(_testInputDir, localFileName);
            var mockData = new byte[] { 0xCA, 0xFE, 0xBA, 0xBE };
            await File.WriteAllBytesAsync(localPath, mockData);

            var manager = new AssetManager(_testOutputDir, _testInputDir); // No http client needed for local

            // Act
            var result = await manager.GetBase64Async(localFileName);

            // Assert
            var expectedBase64 = Convert.ToBase64String(mockData);
            Assert.Equal($"data:image/png;base64,{expectedBase64}", result);
        }

        [Fact]
        public async Task HtmlAssetProcessor_ProcessHtmlAsync_OfflineMode_ReplacesLinks()
        {
            // Arrange
            var mockHandler = new MockHttpMessageHandler(request =>
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(new byte[0]) });
            });
            var httpClient = new HttpClient(mockHandler);
            var manager = new AssetManager(_testOutputDir, _testInputDir, httpClient);
            var processor = new HtmlAssetProcessor(manager, embedAssets: false, offlineMode: true);

            var html = $"<p><img src=\"{_testImageUrl}\" alt=\"Test Image\"></p>";

            // Act
            var result = await processor.ProcessHtmlAsync(html);

            // Assert
            Assert.Contains("src=\"assets/", result);
            Assert.DoesNotContain(_testImageUrl, result);
        }

        [Fact]
        public async Task HtmlAssetProcessor_ProcessHtmlAsync_EmbedAssets_ReplacesLinksWithBase64()
        {
            // Arrange
            var mockData = new byte[] { 0x01, 0x02 };
            var mockHandler = new MockHttpMessageHandler(request =>
            {
                var content = new ByteArrayContent(mockData);
                content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
            });
            var httpClient = new HttpClient(mockHandler);
            var manager = new AssetManager(_testOutputDir, _testInputDir, httpClient);
            var processor = new HtmlAssetProcessor(manager, embedAssets: true, offlineMode: false);

            var html = $"<img src=\"{_testImageUrl}\">";

            // Act
            var result = await processor.ProcessHtmlAsync(html);

            // Assert
            Assert.Contains("data:image/jpeg;base64,", result);
            Assert.DoesNotContain(_testImageUrl, result);
        }
        
        [Fact]
        public async Task HtmlAssetProcessor_ProcessHtmlAsync_NoFlags_ReturnsOriginal()
        {
             // Arrange
            var manager = new AssetManager(_testOutputDir, _testInputDir);
            var processor = new HtmlAssetProcessor(manager, embedAssets: false, offlineMode: false);

            var html = $"<img src=\"{_testImageUrl}\">";

            // Act
            var result = await processor.ProcessHtmlAsync(html);
            await Task.Yield(); // Explicit await to satisfy CS1998

            // Assert
            Assert.Equal(html, result);
        }
    }
}
