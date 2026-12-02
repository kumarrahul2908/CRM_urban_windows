using System.Net;
using Udc.Client;

namespace Udc.Client.Tests;

public class UpdateCheckerTests
{
    private const string Repo = "kumarrahul2908/urban-dry-clean-releases";

    private static string Release(string tag, string assets = """[{"name":"UrbanDryCleanCRM-Setup.exe","browser_download_url":"https://github.com/kumarrahul2908/urban-dry-clean-releases/releases/download/v0.1.40/UrbanDryCleanCRM-Setup.exe"}]""", string htmlUrl = "https://github.com/kumarrahul2908/urban-dry-clean-releases/releases/tag/v0.1.40") =>
        $$"""{"tag_name":"{{tag}}","html_url":"{{htmlUrl}}","body":"Automated build.","assets":{{assets}}}""";

    private static UpdateChecker Checker(HttpStatusCode status, string body, out FakeHttpMessageHandler handler)
    {
        handler = new FakeHttpMessageHandler(status, body);
        return new UpdateChecker(Repo, handler);
    }

    [Fact]
    public async Task NewerRelease_IsReportedAsAvailable_WithTheInstallerLink()
    {
        using var checker = Checker(HttpStatusCode.OK, Release("v0.1.40"), out _);

        var r = await checker.CheckAsync(new Version(0, 1, 32, 0));

        Assert.Equal(UpdateStatus.UpdateAvailable, r.Status);
        Assert.Equal(new Version(0, 1, 40, 0), r.LatestVersion);
        Assert.EndsWith("UrbanDryCleanCRM-Setup.exe", r.InstallerUrl);
        Assert.EndsWith("releases/tag/v0.1.40", r.ReleaseUrl);
        Assert.Equal("Automated build.", r.ReleaseNotes);
    }

    [Fact]
    public async Task SameVersion_IsUpToDate_EvenWhenTheAssemblyVersionHasAFourthPart()
    {
        using var checker = Checker(HttpStatusCode.OK, Release("v0.1.32"), out _);

        var r = await checker.CheckAsync(new Version(0, 1, 32, 0));

        Assert.Equal(UpdateStatus.UpToDate, r.Status);
    }

    [Fact]
    public async Task OlderRelease_IsUpToDate()
    {
        using var checker = Checker(HttpStatusCode.OK, Release("v0.1.5"), out _);

        var r = await checker.CheckAsync(new Version(0, 1, 32, 0));

        Assert.Equal(UpdateStatus.UpToDate, r.Status);
    }

    [Fact]
    public async Task NoReleasesYet_Is404()
    {
        using var checker = Checker(HttpStatusCode.NotFound, """{"message":"Not Found"}""", out _);

        var r = await checker.CheckAsync(new Version(0, 1, 0, 0));

        Assert.Equal(UpdateStatus.NoReleasesYet, r.Status);
    }

    [Fact]
    public async Task RateLimit_IsACheckFailure_NotACrash()
    {
        using var checker = Checker(HttpStatusCode.Forbidden, """{"message":"rate limit exceeded"}""", out _);

        var r = await checker.CheckAsync(new Version(0, 1, 0, 0));

        Assert.Equal(UpdateStatus.CheckFailed, r.Status);
        Assert.Contains("403", r.ErrorMessage);
    }

    [Fact]
    public async Task NetworkError_IsACheckFailure()
    {
        using var checker = new UpdateChecker(Repo, new ThrowingHandler());

        var r = await checker.CheckAsync(new Version(0, 1, 0, 0));

        Assert.Equal(UpdateStatus.CheckFailed, r.Status);
        Assert.Contains("Could not reach GitHub", r.ErrorMessage);
    }

    [Fact]
    public async Task MalformedJson_IsACheckFailure()
    {
        using var checker = Checker(HttpStatusCode.OK, "this is not json", out _);

        var r = await checker.CheckAsync(new Version(0, 1, 0, 0));

        Assert.Equal(UpdateStatus.CheckFailed, r.Status);
    }

    [Fact]
    public async Task ATagThatIsNotAVersion_IsACheckFailure_NamingTheTag()
    {
        using var checker = Checker(HttpStatusCode.OK, Release("nightly-build"), out _);

        var r = await checker.CheckAsync(new Version(0, 1, 0, 0));

        Assert.Equal(UpdateStatus.CheckFailed, r.Status);
        Assert.Contains("nightly-build", r.ErrorMessage);
    }

    [Fact]
    public async Task TheInstallerIsTheExeAsset_EvenWhenOtherAssetsComeFirst()
    {
        const string assets = """
        [{"name":"notes.zip","browser_download_url":"https://github.com/o/r/releases/download/v0.1.40/notes.zip"},
         {"name":"Setup.EXE","browser_download_url":"https://github.com/o/r/releases/download/v0.1.40/Setup.EXE"}]
        """;
        using var checker = Checker(HttpStatusCode.OK, Release("v0.1.40", assets), out _);

        var r = await checker.CheckAsync(new Version(0, 1, 0, 0));

        Assert.EndsWith("Setup.EXE", r.InstallerUrl);
    }

    [Fact]
    public async Task AReleaseWithoutAnInstallerAsset_StillReportsTheUpdate_WithoutAnInstallerLink()
    {
        using var checker = Checker(HttpStatusCode.OK, Release("v0.1.40", "[]"), out _);

        var r = await checker.CheckAsync(new Version(0, 1, 0, 0));

        Assert.Equal(UpdateStatus.UpdateAvailable, r.Status);
        Assert.Null(r.InstallerUrl);
        Assert.NotNull(r.ReleaseUrl);
    }

    [Fact]
    public async Task LinksThatAreNotHttpsGitHub_AreDropped()
    {
        const string assets = """[{"name":"Setup.exe","browser_download_url":"https://evil.example/Setup.exe"}]""";
        using var checker = Checker(HttpStatusCode.OK, Release("v0.1.40", assets, htmlUrl: "file:///C:/Windows/System32/cmd.exe"), out _);

        var r = await checker.CheckAsync(new Version(0, 1, 0, 0));

        Assert.Equal(UpdateStatus.UpdateAvailable, r.Status);
        Assert.Null(r.InstallerUrl);
        Assert.Null(r.ReleaseUrl);
    }

    [Fact]
    public async Task AsksTheLatestReleaseEndpointOfTheConfiguredRepo_WithAUserAgent()
    {
        using var checker = Checker(HttpStatusCode.OK, Release("v0.1.40"), out var handler);

        await checker.CheckAsync(new Version(0, 1, 0, 0));

        Assert.Equal($"/repos/{Repo}/releases/latest", handler.LastRequest!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Get, handler.LastRequest.Method);
        Assert.Contains("UrbanDryCleanCRM", handler.LastRequest.Headers.UserAgent.ToString());
    }

    [Theory]
    [InlineData("v1.2.3", 1, 2, 3, 0)]
    [InlineData("1.2", 1, 2, 0, 0)]
    [InlineData("V0.1.40-beta", 0, 1, 40, 0)]
    [InlineData("0.1.40+abc", 0, 1, 40, 0)]
    [InlineData("1.2.3.4", 1, 2, 3, 4)]
    public void TryParseTag_AcceptsVersionLikeTags(string tag, int major, int minor, int build, int revision)
    {
        Assert.True(UpdateChecker.TryParseTag(tag, out var v));
        Assert.Equal(new Version(major, minor, build, revision), v);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("latest")]
    [InlineData("1.2.3.4.5")]
    [InlineData("1.x.3")]
    [InlineData("-1.2.3")]
    public void TryParseTag_RejectsEverythingElse(string tag)
    {
        Assert.False(UpdateChecker.TryParseTag(tag, out _));
    }

    [Theory]
    [InlineData("https://github.com/o/r/releases/download/v1/Setup.exe", true)]
    [InlineData("https://objects.githubusercontent.com/abc", true)]
    [InlineData("http://github.com/o/r", false)]
    [InlineData("https://github.com.evil.example/Setup.exe", false)]
    [InlineData("https://github.com@evil.example/Setup.exe", false)]
    [InlineData("ftp://github.com/x", false)]
    [InlineData("not a url", false)]
    [InlineData(null, false)]
    public void TrustedUrl_OnlyAllowsHttpsOnGitHubHosts(string? url, bool trusted)
    {
        Assert.Equal(trusted, UpdateChecker.TrustedUrl(url) is not null);
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("no network");
    }
}
