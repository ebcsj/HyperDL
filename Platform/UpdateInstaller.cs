using System.IO;
using System.Net;
using System.Net.Http;
using HyperDL.Core;

namespace HyperDL.Platform;

public sealed record DownloadedUpdate(
    string InstallerPath,
    string ExpectedSha256,
    string ActualSha256,
    bool Verified);

/// <summary>
/// Downloads a release installer and verifies it against the release's
/// SHA256SUMS.txt. Verification failure discards the file: a corrupted or
/// tampered installer is never executed.
/// </summary>
public static class UpdateInstaller
{
    private static readonly HttpClient Client = CreateClient();

    /// <summary>Finds the expected hash for a file inside SHA256SUMS.txt content.</summary>
    public static string? ParseSums(string content, string fileName)
    {
        foreach (var line in content.Split('\n'))
        {
            var parts = line.Trim().Split(
                [' ', '\t'],
                2,
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length != 2)
            {
                continue;
            }

            var hash = parts[0].Trim();
            if (hash.Length != 64 || !hash.All(Uri.IsHexDigit))
            {
                continue;
            }

            // sha256sum's binary mode prefixes the file name with "*".
            var listedName = parts[1].TrimStart('*').Trim();
            if (listedName.Equals(fileName, StringComparison.OrdinalIgnoreCase))
            {
                return hash;
            }
        }

        return null;
    }

    /// <summary>
    /// Returns true when an update asset points at the project's GitHub release
    /// over HTTPS. The redirect to GitHub's object storage is handled by the
    /// HTTP client after this initial validation.
    /// </summary>
    public static bool IsTrustedAssetUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            uri.Scheme != Uri.UriSchemeHttps)
        {
            return false;
        }

        // Restrict to this project's release assets, not arbitrary GitHub
        // subdomains or repositories.
        return uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) &&
               uri.AbsolutePath.StartsWith(
                   "/ebcsj/HyperDL/releases/",
                   StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<DownloadedUpdate?> DownloadAndVerifyAsync(
        UpdateInfo info,
        string destinationDirectory,
        IProgress<double>? progress,
        CancellationToken cancellationToken = default)
    {
        var installerUrl = info.InstallerUrl;
        var sumsUrl = info.SumsUrl;
        if (!IsTrustedAssetUrl(installerUrl) || !IsTrustedAssetUrl(sumsUrl))
        {
            return null;
        }

        Directory.CreateDirectory(destinationDirectory);
        var installerName = GetSafeAssetName(installerUrl!);
        if (installerName is null)
        {
            return null;
        }

        var installerPath = Path.Combine(destinationDirectory, installerName);
        var sumsPath = Path.Combine(destinationDirectory, "SHA256SUMS.txt");
        try
        {
            await DownloadFileAsync(installerUrl!, installerPath, progress, cancellationToken)
                .ConfigureAwait(false);

            await DownloadFileAsync(sumsUrl!, sumsPath, null, cancellationToken)
                .ConfigureAwait(false);
            var expected = ParseSums(await File.ReadAllTextAsync(sumsPath, cancellationToken)
                .ConfigureAwait(false), installerName);
            if (expected is null)
            {
                return null;
            }

            var actual = await FileHash.ComputeSha256Async(installerPath, cancellationToken)
                .ConfigureAwait(false);
            var verified = string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
            if (!verified)
            {
                return null;
            }

            return new DownloadedUpdate(installerPath, expected, actual, verified);
        }
        catch
        {
            // Never leave a partial installer or sums file behind on failure.
            TryDelete(installerPath);
            TryDelete(sumsPath);
            throw;
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // Best effort cleanup.
        }
    }

    private static string? GetSafeAssetName(string url)
    {
        var rawName = Uri.UnescapeDataString(new Uri(url).Segments[^1]);
        var fileName = Path.GetFileName(rawName);
        if (string.IsNullOrWhiteSpace(fileName) ||
            fileName is "." or ".." ||
            fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            return null;
        }

        return fileName;
    }

    private static async Task DownloadFileAsync(
        string url,
        string destinationPath,
        IProgress<double>? progress,
        CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        using var response = await Client.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength;
        await using var source = await response.Content.ReadAsStreamAsync(cancellationToken)
            .ConfigureAwait(false);
        await using var target = new FileStream(
            destinationPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None,
            64 * 1024,
            FileOptions.Asynchronous | FileOptions.SequentialScan);

        // HttpClient.Timeout stops applying once response headers arrive, so
        // enforce an idle-read timeout here to avoid a stalled update forever.
        using var readTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var buffer = new byte[64 * 1024];
        long written = 0;
        while (true)
        {
            readTimeout.CancelAfter(TimeSpan.FromSeconds(30));
            int read;
            try
            {
                read = await source.ReadAsync(buffer, readTimeout.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (
                readTimeout.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException("The update download stalled.");
            }

            if (read == 0)
            {
                break;
            }

            await target.WriteAsync(buffer.AsMemory(0, read), cancellationToken)
                .ConfigureAwait(false);
            written += read;
            if (progress is not null && total is > 0)
            {
                progress.Report(written * 100d / total.Value);
            }
        }

        await target.FlushAsync(cancellationToken).ConfigureAwait(false);
    }

    private static HttpClient CreateClient()
    {
        var handler = new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(15),
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            AutomaticDecompression = System.Net.DecompressionMethods.None,
            UseCookies = false
        };
        return new HttpClient(handler) { Timeout = TimeSpan.FromMinutes(10) };
    }
}
