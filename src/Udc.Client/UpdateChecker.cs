using System.Globalization;
using System.Net;
using System.Text.Json;

namespace Udc.Client;

public enum UpdateStatus { UpToDate, UpdateAvailable, NoReleasesYet, CheckFailed }

public sealed class UpdateCheckResult
{
    public UpdateStatus Status { get; init; }
    public Version? LatestVersion { get; init; }
    public string? ReleaseUrl { get; init; }
    public string? InstallerUrl { get; init; }
    public string? ReleaseNotes { get; init; }
    public string? ErrorMessage { get; init; }
}

/// <summary>
/// Asks GitHub for the latest release of the public, releases-only repo the CI publishes the
/// installer to, and compares its tag (<c>v0.1.42</c>) with the running app's version. This only
/// tells the user an update exists and where to download it - it never installs anything by
/// itself (the installer is unsigned, and replacing a running app is the installer's job).
/// The source repos can stay private: nothing here touches them.
/// </summary>
public sealed class UpdateChecker : IDisposable
{
    public const string DefaultRepo = "kumarrahul2908/urban-dry-clean-releases";

    private readonly HttpClient _http;
    private readonly string _repo;

    public UpdateChecker() : this(DefaultRepo, new HttpClientHandler())
    {
    }

    /// <summary>Test hook: inject a fake <see cref="HttpMessageHandler"/> instead of hitting GitHub.</summary>
    public UpdateChecker(string repo, HttpMessageHandler handler)
    {
        _repo = repo;
        _http = new HttpClient(handler) { BaseAddress = new Uri("https://api.github.com/"), Timeout = TimeSpan.FromSeconds(10) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("UrbanDryCleanCRM-UpdateCheck");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public async Task<UpdateCheckResult> CheckAsync(Version current, CancellationToken ct = default)
    {
        HttpResponseMessage resp;
        try
        {
            resp = await _http.GetAsync($"repos/{_repo}/releases/latest", ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return Failed("Could not reach GitHub to check for updates. Check the internet connection.");
        }

        using (resp)
        {
            if (resp.StatusCode == HttpStatusCode.NotFound)
                return new UpdateCheckResult { Status = UpdateStatus.NoReleasesYet };
            if (!resp.IsSuccessStatusCode)
                return Failed($"GitHub returned HTTP {(int)resp.StatusCode} for the update check.");

            try
            {
                var json = await resp.Content.ReadAsStringAsync(ct);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                var tag = root.GetProperty("tag_name").GetString() ?? "";
                if (!TryParseTag(tag, out var latest))
                    return Failed($"The latest release's tag \"{tag}\" is not a version number.");

                var releaseUrl = TrustedUrl(root.TryGetProperty("html_url", out var h) && h.ValueKind == JsonValueKind.String ? h.GetString() : null);
                string? installerUrl = null;
                if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assets.EnumerateArray())
                    {
                        var name = asset.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
                        if (name is null || !name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) continue;
                        installerUrl = TrustedUrl(asset.TryGetProperty("browser_download_url", out var u) && u.ValueKind == JsonValueKind.String ? u.GetString() : null);
                        if (installerUrl is not null) break;
                    }
                }
                var notes = root.TryGetProperty("body", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() : null;

                var newer = Normalize(latest).CompareTo(Normalize(current)) > 0;
                return new UpdateCheckResult
                {
                    Status = newer ? UpdateStatus.UpdateAvailable : UpdateStatus.UpToDate,
                    LatestVersion = latest,
                    ReleaseUrl = releaseUrl,
                    InstallerUrl = installerUrl,
                    ReleaseNotes = notes,
                };
            }
            catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                return Failed("GitHub's answer to the update check was not understood.");
            }
        }
    }

    /// <summary>"v0.1.42", "0.1.42", "V1.2-beta" -> a 4-part version; false for anything that is not numeric.</summary>
    public static bool TryParseTag(string? tag, out Version version)
    {
        version = new Version(0, 0, 0, 0);
        if (string.IsNullOrWhiteSpace(tag)) return false;
        var core = tag.Trim().TrimStart('v', 'V');
        var cut = core.IndexOfAny(new[] { '-', '+' });
        if (cut >= 0) core = core[..cut];

        var parts = core.Split('.');
        if (parts.Length is < 1 or > 4) return false;
        var nums = new int[4];
        for (var i = 0; i < parts.Length; i++)
            if (!int.TryParse(parts[i], NumberStyles.None, CultureInfo.InvariantCulture, out nums[i])) return false;

        version = new Version(nums[0], nums[1], nums[2], nums[3]);
        return true;
    }

    /// <summary>Only ever hand back https links on GitHub's own hosts, since the app opens this in the browser.</summary>
    public static string? TrustedUrl(string? url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps) return null;
        var host = u.Host;
        var ok = host.Equals("github.com", StringComparison.OrdinalIgnoreCase)
                 || host.EndsWith(".github.com", StringComparison.OrdinalIgnoreCase)
                 || host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase);
        return ok ? url : null;
    }

    private static Version Normalize(Version v) => new(Math.Max(v.Major, 0), Math.Max(v.Minor, 0), Math.Max(v.Build, 0), Math.Max(v.Revision, 0));

    private static UpdateCheckResult Failed(string message) => new() { Status = UpdateStatus.CheckFailed, ErrorMessage = message };

    public void Dispose() => _http.Dispose();
}
