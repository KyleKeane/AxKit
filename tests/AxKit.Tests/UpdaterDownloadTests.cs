using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using AxKit.Core.Updates;

namespace AxKit.Tests;

/// <summary>
/// The updater's main protection, run whole (docs/axKit/SPEC.md AX-3.4): nothing of a downloaded zip is extracted
/// unless its signature checks against the release key, and GitHub's digest matches when one is given; and the program
/// inside must be the version the release names. Each test hands <c>Updater.DownloadAsync</c> a stand-in handler, a
/// folder of its own and a key made for the test: no test contacts a host or touches the account's updates folder.
/// </summary>
public sealed class UpdaterDownloadTests : IDisposable
{
    private const string ZipUrl = "https://github.com/KyleKeane/AxKit/releases/download/v9.9.9/AxKit-win-x64.zip";
    private const string SignatureUrl = ZipUrl + ".sig";

    private readonly TempFolder _temp = new("axkit-updater");
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

    // A program file that says its version: this test project's own Core library, under the name of the program.
    private static readonly string ProgramFile = typeof(Updater).Assembly.Location;
    private static readonly Version Inside = UpdateCheck.ParseVersion(FileVersionInfo.GetVersionInfo(ProgramFile).FileVersion ?? string.Empty)!;

    public void Dispose()
    {
        _key.Dispose();
        _temp.Dispose();
    }

    private string PublicKey
    {
        get
        {
            var point = _key.ExportParameters(false).Q;
            return Convert.ToBase64String([.. point.X!, .. point.Y!]);
        }
    }

    private static byte[] Zip(bool withInstaller = true)
    {
        using var memory = new MemoryStream();
        using (var zip = new ZipArchive(memory, ZipArchiveMode.Create, leaveOpen: true))
        {
            zip.CreateEntryFromFile(ProgramFile, "AxKit.exe");
            if (withInstaller)
            {
                using var writer = new StreamWriter(zip.CreateEntry("install.ps1").Open(), Encoding.UTF8);
                writer.Write("# the installer");
            }
        }

        return memory.ToArray();
    }

    private static string Signed(byte[] zip, ECDsa key) => Convert.ToBase64String(key.SignHash(SHA256.HashData(zip)));

    private static ReleaseInfo Release(Version? named = null, string? digest = null, bool signed = true) =>
        new(named ?? Inside, "v9.9.9", string.Empty, UpdateCheck.ReleasesPage, ZipUrl, 0)
        {
            ZipDigest = digest,
            SignatureUrl = signed ? SignatureUrl : null,
        };

    private sealed class StandIn(byte[] zip, string signature) : HttpMessageHandler
    {
        public List<string> Asked { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var address = request.RequestUri!.AbsoluteUri;
            Asked.Add(address);
            return Task.FromResult(address switch
            {
                ZipUrl => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(zip) },
                SignatureUrl => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(signature) },
                _ => new HttpResponseMessage(HttpStatusCode.NotFound),
            });
        }
    }

    private Task<string> Download(ReleaseInfo release, StandIn standIn, string running = "0.0.1") =>
        Updater.DownloadAsync(release, new HttpClient(standIn), _temp.Path, PublicKey, running, CancellationToken.None);

    private string VersionFolder => Path.Combine(_temp.Path, Inside.ToString(3));

    private void NothingIsLeft()
    {
        Assert.False(Directory.Exists(VersionFolder), "A folder of the download stayed.");
        Assert.Empty(Directory.GetFiles(_temp.Path, "*.zip"));
    }

    [Fact]
    public async Task A_zip_the_release_key_signed_is_extracted_and_the_zip_removed()
    {
        var zip = Zip();
        var standIn = new StandIn(zip, Signed(zip, _key));

        var folder = await Download(Release(digest: "sha256:" + Convert.ToHexString(SHA256.HashData(zip)).ToLowerInvariant()), standIn);

        Assert.Equal(VersionFolder, folder);
        Assert.True(File.Exists(Path.Combine(folder, "AxKit.exe")));
        Assert.True(File.Exists(Path.Combine(folder, "install.ps1")));
        Assert.Empty(Directory.GetFiles(_temp.Path, "*.zip"));
        Assert.Equal([SignatureUrl, ZipUrl], standIn.Asked);
    }

    [Fact]
    public async Task A_zip_another_key_signed_is_never_extracted()
    {
        var zip = Zip();
        using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => Download(Release(), new StandIn(zip, Signed(zip, other))));

        Assert.Contains("nothing was installed", refused.Message);
        NothingIsLeft();
    }

    [Fact]
    public async Task A_zip_changed_after_it_was_signed_is_never_extracted()
    {
        var signedZip = Zip();
        var served = Zip(withInstaller: false);

        await Assert.ThrowsAsync<InvalidOperationException>(() => Download(Release(), new StandIn(served, Signed(signedZip, _key))));

        NothingIsLeft();
    }

    [Fact]
    public async Task A_signature_that_is_no_signature_is_refused()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => Download(Release(), new StandIn(Zip(), "<html>Not Found</html>")));

        NothingIsLeft();
    }

    [Fact]
    public async Task A_release_without_a_signature_is_refused_before_anything_is_asked()
    {
        var zip = Zip();
        var standIn = new StandIn(zip, Signed(zip, _key));

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => Download(Release(signed: false), standIn));

        Assert.Contains("not signed", refused.Message);
        Assert.Empty(standIn.Asked);
        NothingIsLeft();
    }

    [Fact]
    public async Task A_signed_zip_that_is_not_the_one_of_GitHubs_digest_is_never_extracted()
    {
        var zip = Zip();

        await Assert.ThrowsAsync<InvalidOperationException>(() => Download(Release(digest: "sha256:" + new string('0', 64)), new StandIn(zip, Signed(zip, _key))));

        NothingIsLeft();
    }

    [Fact]
    public async Task A_signed_program_of_another_version_than_the_release_names_is_deleted()
    {
        var zip = Zip();
        var named = new Version(Inside.Major + 1, 0, 0);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => Download(Release(named), new StandIn(zip, Signed(zip, _key))));

        Assert.Contains("Nothing was installed", refused.Message);
        Assert.False(Directory.Exists(Path.Combine(_temp.Path, named.ToString(3))), "The folder of the refused program stayed.");
    }

    [Fact]
    public async Task A_signed_program_that_is_not_newer_than_the_one_running_is_deleted()
    {
        var zip = Zip();

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => Download(Release(), new StandIn(zip, Signed(zip, _key)), running: Inside.ToString(3)));

        Assert.Contains("not newer", refused.Message);
        Assert.False(Directory.Exists(VersionFolder), "The folder of the refused program stayed.");
    }

    /// <summary>
    /// Security rule SR-51: every download is made afresh and nothing of an earlier one is kept. The updates folder
    /// holds an earlier version's folder, a folder of this very version with a file the release does not have, and a zip
    /// of this version's name with other bytes, as another program could have left them; the update asks GitHub for the
    /// zip all the same, and afterwards only the new version's folder is there, holding what the release's zip holds.
    /// </summary>
    [Fact]
    public async Task An_update_is_downloaded_afresh_and_no_earlier_download_is_kept()
    {
        const string rule = "Security rule SR-51: The updater downloads an update afresh every time and keeps no earlier download";
        var earlier = Path.Combine(_temp.Path, "0.0.1");
        Directory.CreateDirectory(earlier);
        File.WriteAllText(Path.Combine(earlier, "install.ps1"), "# an earlier download");
        Directory.CreateDirectory(VersionFolder);
        File.WriteAllText(Path.Combine(VersionFolder, "planted.txt"), "not of the release");
        File.WriteAllText(Path.Combine(_temp.Path, $"AxKit-{Inside.ToString(3)}{UpdateCheck.ZipSuffix}"), "not a zip");
        var zip = Zip();
        var standIn = new StandIn(zip, Signed(zip, _key));

        var folder = await Download(Release(), standIn);

        Assert.True(standIn.Asked.Contains(ZipUrl), rule + ": the zip was not downloaded.");
        Assert.True(!Directory.Exists(earlier), rule + ": an earlier version's download stayed.");
        Assert.True(!File.Exists(Path.Combine(folder, "planted.txt")), rule + ": a file of an earlier download of this version stayed in its folder.");
        Assert.Equal([VersionFolder], Directory.GetDirectories(_temp.Path));
        Assert.Empty(Directory.GetFiles(_temp.Path));
    }

    [Fact]
    public async Task A_signed_zip_without_the_installer_is_refused()
    {
        var zip = Zip(withInstaller: false);

        var refused = await Assert.ThrowsAsync<InvalidOperationException>(() => Download(Release(), new StandIn(zip, Signed(zip, _key))));

        Assert.Contains("install.ps1", refused.Message);
    }
}
