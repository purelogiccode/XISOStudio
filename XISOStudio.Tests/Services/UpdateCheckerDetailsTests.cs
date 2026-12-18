using System.Net;
using System.Text;
using XISOStudio.Interfaces;
using XISOStudio.Services;
using Xunit;

namespace XISOStudio.Tests.Services;

/// <summary>Tests release asset parsing in <c>UpdateChecker.CheckForUpdateWithDetailsAsync</c>.</summary>
public sealed class UpdateCheckerDetailsTests
{
    private const string ReleaseJson = """
        {
          "tag_name": "release_4.0.0",
          "html_url": "https://github.com/purelogiccode/XISOStudio/releases/tag/release_4.0.0",
          "assets": [
            {
              "name": "XISOStudio-4.0.0-win-x64.zip",
              "browser_download_url": "https://github.com/purelogiccode/XISOStudio/releases/download/release_4.0.0/XISOStudio-4.0.0-win-x64.zip",
              "size": 12345
            },
            {
              "name": "SHA256SUMS.txt",
              "browser_download_url": "https://github.com/purelogiccode/XISOStudio/releases/download/release_4.0.0/SHA256SUMS.txt",
              "size": 256
            }
          ]
        }
        """;

    [Fact]
    public async Task CheckForUpdateWithDetailsAsyncReturnsAssets()
    {
        var handler = new StaticHandler(ReleaseJson);
        using var httpClient = new HttpClient(handler);
        var checker = new UpdateChecker(httpClient, "3.3.4", new TestLogger().Logger);

        var result = await checker.CheckForUpdateWithDetailsAsync();

        Assert.True(result.CheckSucceeded);
        Assert.NotNull(result.Update);
        Assert.Equal("4.0.0", result.Update.Version);
        Assert.Equal("https://github.com/purelogiccode/XISOStudio/releases/tag/release_4.0.0",
            result.Update.ReleaseUrl);
        Assert.Equal(2, result.Update.Assets.Count);
        Assert.Equal("XISOStudio-4.0.0-win-x64.zip", result.Update.Assets[0].Name);
        Assert.Equal(12345, result.Update.Assets[0].Size);
        Assert.Contains("XISOStudio-4.0.0-win-x64.zip", result.Update.Assets[0].BrowserDownloadUrl,
            StringComparison.Ordinal);
        Assert.Equal("SHA256SUMS.txt", result.Update.Assets[1].Name);
    }

    [Fact]
    public async Task CheckForUpdateAsyncStillReturnsTupleFromDetails()
    {
        var handler = new StaticHandler(ReleaseJson);
        using var httpClient = new HttpClient(handler);
        IUpdateChecker checker = new UpdateChecker(httpClient, "3.3.4", new TestLogger().Logger);

        var (checkSucceeded, isNew, latestVersion, downloadUrl) = await checker.CheckForUpdateAsync();

        Assert.True(checkSucceeded);
        Assert.True(isNew);
        Assert.Equal("4.0.0", latestVersion);
        Assert.Equal("https://github.com/purelogiccode/XISOStudio/releases/tag/release_4.0.0", downloadUrl);
    }

    [Fact]
    public async Task CheckForUpdateWithDetailsAsyncMissingAssetsReturnsEmptyList()
    {
        var handler = new StaticHandler("""
            {
              "tag_name": "release_4.0.0",
              "html_url": "https://github.com/purelogiccode/XISOStudio/releases/tag/release_4.0.0"
            }
            """);
        using var httpClient = new HttpClient(handler);
        var checker = new UpdateChecker(httpClient, "3.3.4", new TestLogger().Logger);

        var result = await checker.CheckForUpdateWithDetailsAsync();

        Assert.True(result.CheckSucceeded);
        Assert.NotNull(result.Update);
        Assert.Empty(result.Update.Assets);
    }

    [Fact]
    public async Task CheckForUpdateWithDetailsAsyncCanceledReturnsFailedCheck()
    {
        var handler = new StaticHandler(ReleaseJson);
        using var httpClient = new HttpClient(handler);
        var checker = new UpdateChecker(httpClient, "3.3.4", new TestLogger().Logger);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await checker.CheckForUpdateWithDetailsAsync(cts.Token);

        Assert.False(result.CheckSucceeded);
        Assert.Null(result.Update);
    }

    private sealed class StaticHandler : HttpMessageHandler
    {
        private readonly string _json;

        internal StaticHandler(string json)
        {
            _json = json;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_json, Encoding.UTF8, "application/json")
            });
        }
    }
}
