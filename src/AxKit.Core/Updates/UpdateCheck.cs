using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

namespace AxKit.Core.Updates;

/// <summary>A published release of the app on GitHub (FR-1.10): its version, its notes and where its zip is.</summary>
public sealed record ReleaseInfo(Version Version, string Tag, string Notes, string PageUrl, string? ZipUrl, long ZipSize)
{
    /// <summary>The zip's SHA-256 as GitHub recorded it on upload ("sha256:…"), when GitHub gives it.</summary>
    public string? ZipDigest { get; init; }

    /// <summary>The zip's signature file, "&lt;zip&gt;.sig" (AX-3.4); a release without one is never installed.</summary>
    public string? SignatureUrl { get; init; }
}

/// <summary>
/// Finds out whether a newer axKit has been released (FR-1.10, D25). A release is a GitHub release of the
/// repository with the zip that publish.ps1 builds attached. The parsing and the version comparison are pure and unit
/// tested; the app makes the one network call through <see cref="FetchLatestAsync"/>.
/// </summary>
public static class UpdateCheck
{
    public const string Repository = "KyleKeane/AxKit";

    /// <summary>The end of the zip's file name, as publish.ps1 names it: <c>AxKit-2.0.0-win-x64.zip</c> (<c>axClaude-1.7.0-win-x64.zip</c> before the bundle).</summary>
    public const string ZipSuffix = "-win-x64.zip";

    /// <summary>The repository's page: Help → About → axKit on GitHub (AX-9.9).</summary>
    public static string RepositoryPage => $"https://github.com/{Repository}";

    public static string ReleasesPage => $"https://github.com/{Repository}/releases";
    public static string LatestReleaseApi => $"https://api.github.com/repos/{Repository}/releases/latest";

    /// <summary>Where every file of this repository's releases is downloaded from; an asset elsewhere is ignored (security rule SR-50).</summary>
    public static string DownloadPrefix => $"https://github.com/{Repository}/releases/download/";

    /// <summary>
    /// The version in a tag or version string: <c>v1.2.3</c>, <c>1.2.3</c> and <c>1.2.3.0</c> all give 1.2.3, <c>1.2</c>
    /// gives 1.2.0; anything else null.
    /// </summary>
    public static Version? ParseVersion(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith('v') || trimmed.StartsWith('V'))
        {
            trimmed = trimmed[1..];
        }

        return Version.TryParse(trimmed, out var version) ? new Version(version.Major, version.Minor, Math.Max(version.Build, 0)) : null;
    }

    /// <summary>True when the release is above the running version (major, minor, build).</summary>
    public static bool IsNewer(ReleaseInfo release, string currentVersion) =>
        ParseVersion(currentVersion) is { } current && release.Version > current;

    /// <summary>
    /// Reads GitHub's "latest release" JSON. Null when it is not a release with a version tag, or not JSON at all.
    /// The zip is the asset whose name ends with <see cref="ZipSuffix"/>; a release without one has no
    /// <see cref="ReleaseInfo.ZipUrl"/>.
    /// </summary>
    public static ReleaseInfo? Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            var tag = JsonElements.GetString(root, "tag_name");
            if (tag is null || ParseVersion(tag) is not { } version)
            {
                return null;
            }

            string? zipUrl = null;
            string? zipName = null;
            string? zipDigest = null;
            long zipSize = 0;
            var urls = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assets.EnumerateArray())
                {
                    // Security rule SR-50: The updater takes a file only from this repository's release address.
                    // AX-3.4: only a file of this repository's releases, never an address
                    // elsewhere that an answer could name.
                    if (JsonElements.GetString(asset, "name") is not { } name || JsonElements.GetString(asset, "browser_download_url") is not { } url || !url.StartsWith(DownloadPrefix, StringComparison.Ordinal))
                    {
                        continue;
                    }

                    urls[name] = url;
                    if (zipUrl is null && name.EndsWith(ZipSuffix, StringComparison.OrdinalIgnoreCase))
                    {
                        zipUrl = url;
                        zipName = name;
                        zipDigest = JsonElements.GetString(asset, "digest");
                        zipSize = asset.TryGetProperty("size", out var size) && size.ValueKind == JsonValueKind.Number ? size.GetInt64() : 0;
                    }
                }
            }

            var notes = (JsonElements.GetString(root, "body") ?? string.Empty).Replace("\r\n", "\n").Trim();
            // The page is opened in the browser at the user's key: only a page under this repository's releases,
            // never an address elsewhere that an answer could name.
            var page = JsonElements.GetString(root, "html_url") is { } named && named.StartsWith(ReleasesPage + "/", StringComparison.Ordinal) ? named : ReleasesPage;
            return new ReleaseInfo(version, tag, notes, page, zipUrl, zipSize)
            {
                ZipDigest = zipDigest,
                SignatureUrl = zipName is not null && urls.TryGetValue(zipName + ReleaseSigning.SignatureSuffix, out var signature) ? signature : null,
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Asks GitHub for the latest release. Null when the repository has none yet; throws when GitHub cannot be reached
    /// or answers with an error, so the caller can say why.
    /// </summary>
    public static async Task<ReleaseInfo?> FetchLatestAsync(HttpClient http, CancellationToken cancellation)
    {
        // A run through axKit Tools the user was not asked about reaches no network (ToolDoor); thrown as a failed request.
        ToolDoor.Network();
        using var request = new HttpRequestMessage(HttpMethod.Get, LatestReleaseApi);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        // Outside call, network, GitHub: asks GitHub for the latest release of this repository, so that the window can
        // say when a newer axKit exists; one GET with the version in the User-Agent header and nothing else about the
        // user; off when the user turns the update check off, run by hand from Check for updates (AX-3, PRIVACY.md).
        using var response = await http.SendAsync(request, cancellation).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return Parse(await response.Content.ReadAsStringAsync(cancellation).ConfigureAwait(false));
    }

    /// <summary>How long a check waits before it asks once more after a failure a moment may cure (<see cref="Passing"/>).</summary>
    public static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(2);

    /// <summary>
    /// A failure a moment may cure: GitHub's name not found, or no connection made. Right after the Microsoft Store's
    /// update the network can still be coming up, and the second check works (AX-3.1). An answer of GitHub's, such as an
    /// error status, is not one: asking again would only repeat it.
    /// </summary>
    public static bool Passing(Exception ex) =>
        ex is HttpRequestException { HttpRequestError: HttpRequestError.NameResolutionError or HttpRequestError.ConnectionError };

    /// <summary>
    /// <paramref name="fetch"/>, and once more after <paramref name="delay"/> when the first failure was a passing one;
    /// the second failure is the caller's to say. <paramref name="retried"/> hears the first failure, for the log.
    /// </summary>
    public static async Task<ReleaseInfo?> FetchWithRetryAsync(Func<CancellationToken, Task<ReleaseInfo?>> fetch, TimeSpan delay, Action<Exception> retried, CancellationToken cancellation)
    {
        try
        {
            return await fetch(cancellation).ConfigureAwait(false);
        }
        catch (Exception ex) when (Passing(ex))
        {
            retried(ex);
        }

        await Task.Delay(delay, cancellation).ConfigureAwait(false);
        return await fetch(cancellation).ConfigureAwait(false);
    }
}
