using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace HyperDL.Platform;

public sealed record UpdateInfo(string Tag, string Url, string? InstallerUrl, string? SumsUrl);

/// <summary>
/// Queries the GitHub Releases API for the latest published release. The
/// check is read-only: it never downloads or installs anything, and any
/// failure simply returns null so startup is never disturbed.
/// </summary>
public static class UpdateChecker
{
    private const string LatestReleaseUrl =
        "https://api.github.com/repos/ebcsj/HyperDL/releases/latest";

    private static readonly HttpClient Client = CreateClient();

    public static async Task<UpdateInfo?> CheckLatestAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseUrl);
            using var response = await Client.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken)
                .ConfigureAwait(false);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            var root = document.RootElement;
            if (root.TryGetProperty("draft", out var draft) && draft.ValueKind == JsonValueKind.True)
            {
                return null;
            }

            var tag = root.TryGetProperty("tag_name", out var tagElement) &&
                      tagElement.ValueKind == JsonValueKind.String
                ? tagElement.GetString()
                : null;
            if (string.IsNullOrWhiteSpace(tag))
            {
                return null;
            }

            var url = root.TryGetProperty("html_url", out var urlElement) &&
                      urlElement.ValueKind == JsonValueKind.String &&
                      !string.IsNullOrWhiteSpace(urlElement.GetString())
                ? urlElement.GetString()!
                : "https://github.com/ebcsj/HyperDL/releases";

            string? installerUrl = null;
            string? sumsUrl = null;
            if (root.TryGetProperty("assets", out var assets) &&
                assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    if (asset.TryGetProperty("name", out var nameElement) &&
                        asset.TryGetProperty("browser_download_url", out var downloadElement) &&
                        nameElement.ValueKind == JsonValueKind.String &&
                        downloadElement.ValueKind == JsonValueKind.String &&
                        nameElement.GetString() is { } assetName &&
                        downloadElement.GetString() is { } downloadUrl)
                    {
                        if (assetName.StartsWith("HyperDL_", StringComparison.OrdinalIgnoreCase) &&
                            assetName.EndsWith("_Setup.exe", StringComparison.OrdinalIgnoreCase))
                        {
                            installerUrl = downloadUrl;
                        }
                        else if (assetName.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
                        {
                            sumsUrl = downloadUrl;
                        }
                    }
                }
            }

            return new UpdateInfo(tag, url, installerUrl, sumsUrl);
        }
        catch
        {
            // Offline, rate-limited, or blocked: update checks are best effort.
            return null;
        }
    }

    private static HttpClient CreateClient()
    {
        var handler = new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(10),
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            AutomaticDecompression = System.Net.DecompressionMethods.None,
            UseCookies = false
        };
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(15) };
        // GitHub's REST API rejects requests without a User-Agent header.
        client.DefaultRequestHeaders.UserAgent.ParseAdd("HyperDL/1.4.1");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        client.DefaultRequestHeaders.TryAddWithoutValidation(
            "X-GitHub-Api-Version", "2022-11-28");
        return client;
    }
}
