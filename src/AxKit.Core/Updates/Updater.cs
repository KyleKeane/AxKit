using System.ComponentModel;
using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace AxKit.Core.Updates;

/// <summary>
/// The bundle's side of updating (docs/axKit/SPEC.md AX-3; axChatCloud's FR-1.10): asks GitHub for the latest release,
/// downloads its zip into <c>%LOCALAPPDATA%\AxKit\updates\&lt;version&gt;</c>, runs that version's own install.ps1 in
/// place while the app keeps running (the running program file is renamed, never overwritten, axChatCloud's D25), and
/// starts the installed program file again when the app closes after Update and restart.
/// </summary>
public static class Updater
{
    private static readonly HttpClient Http = AxKitHttp.Client;

    public static string Folder { get; } = AppPaths.UpdatesFolder;

    /// <summary>What the installer did after this process ended, for a bug report.</summary>
    public static string LogPath { get; } = Path.Combine(AppPaths.LogsFolder, "update.log");

    /// <summary>
    /// A failed update's details to send (AX-3.6): the versions, Windows' version and what went wrong, with the
    /// account's folder in paths, the account name and any e-mail address replaced (<see cref="Redaction"/>), so that
    /// what a user copies is generic. <paramref name="names"/> for a test; the Windows account name otherwise.
    /// </summary>
    public static string FailureDetails(string fromVersion, string toVersion, string appName, string what, IEnumerable<string>? names = null) =>
        Redaction.Redact(string.Join("\n",
        [
            $"axKit {fromVersion} updating to {toVersion} ({appName})",
            $"Windows {Environment.OSVersion.Version}, {(Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit")}",
            what.Trim(),
        ]), names);

    /// <summary>
    /// The latest release, or null when none is published; a passing failure is asked once more (AX-3.1). Throws when
    /// GitHub cannot be reached.
    /// </summary>
    public static Task<ReleaseInfo?> CheckAsync(CancellationToken cancellation) =>
        UpdateCheck.FetchWithRetryAsync(token => UpdateCheck.FetchLatestAsync(Http, token), UpdateCheck.RetryDelay,
            ex => Log.Info("The update check failed once, asking once more: " + ex.Message), cancellation);

    /// <summary>
    /// Downloads and extracts the release's zip and returns the folder that holds the new program file and install.ps1.
    /// Nothing is extracted, let alone run, unless the zip matches the checksum GitHub recorded for it and its
    /// signature checks against the release key built into axKit (AX-3.4, <see cref="ReleaseSigning"/>; security rule
    /// SR-49); a download is always made afresh, never taken from an earlier one, which another program could have
    /// changed (security rule SR-51). <paramref name="progress"/>, when given, hears the percentage downloaded each time it changes
    /// (the window shows it on a progress bar, AX-3.2).
    /// </summary>
    public static Task<string> DownloadAsync(ReleaseInfo release, CancellationToken cancellation, IProgress<int>? progress = null) =>
        DownloadAsync(release, Http, Folder, ReleaseSigning.PublicKey, BundleInfo.Version, cancellation, progress);

    /// <summary>
    /// The same with its four givens handed in, for the tests, which run it whole against a stand-in handler: the
    /// client, the updates folder, the public half the signature is checked against and the version that is running.
    /// </summary>
    public static async Task<string> DownloadAsync(ReleaseInfo release, HttpClient http, string updates, string publicKey, string running, CancellationToken cancellation, IProgress<int>? progress = null)
    {
        if (release.ZipUrl is null)
        {
            throw new InvalidOperationException("The release has no Windows zip attached.");
        }

        if (release.SignatureUrl is null)
        {
            throw new InvalidOperationException("The release is not signed, so axKit does not install it. Its page on GitHub has the zip for a manual install, if you trust where it came from.");
        }

        var version = release.Version.ToString(3);
        var folder = Path.Combine(updates, version);
        ToolDoor.Network();
        ToolDoor.WriteFile(updates, folder);
        Directory.CreateDirectory(updates); // Data written, updates: the download of an update.
        // Outside call, network, GitHub: downloads the release's signature file from this repository's release page,
        // the only address the updater accepts; it is checked against the zip before anything is installed (AX-3.4).
        var signature = await http.GetStringAsync(release.SignatureUrl, cancellation).ConfigureAwait(false);
        // Security rule SR-51: The updater downloads an update afresh every time and keeps no earlier download.
        // Nothing earlier is kept or reused: earlier downloads are about 45 MB each, and a folder from before could
        // have been changed since it was checked.
        foreach (var old in Directory.GetDirectories(updates))
        {
            try
            {
                Directory.Delete(old, recursive: true); // Data written, updates: the download of an update.
            }
            catch (IOException)
            {
                // Still in use; the next update tries again.
            }
            catch (UnauthorizedAccessException)
            {
                // A folder of another account's copy, or read-only: left for the next update.
            }
        }

        var zip = Path.Combine(updates, $"AxKit-{version}{UpdateCheck.ZipSuffix}");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        // Outside call, network, GitHub: downloads the release's zip from this repository's release page, hashed as it
        // arrives; it is installed only if the hash matches GitHub's digest of the file and the release key's signature
        // (AX-3.4).
        using (var response = await http.GetAsync(release.ZipUrl, HttpCompletionOption.ResponseHeadersRead, cancellation).ConfigureAwait(false))
        {
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? release.ZipSize;
            try
            {
                await using var file = File.Create(zip); // Data written, updates: the download of an update.
                await using var stream = await response.Content.ReadAsStreamAsync(cancellation).ConfigureAwait(false);
                var buffer = new byte[64 * 1024];
                long done = 0;
                var lastPercent = -1;
                int read;
                while ((read = await stream.ReadAsync(buffer, cancellation).ConfigureAwait(false)) > 0)
                {
                    await file.WriteAsync(buffer.AsMemory(0, read), cancellation).ConfigureAwait(false);
                    hash.AppendData(buffer, 0, read);
                    done += read;
                    if (progress is not null && total > 0)
                    {
                        var percent = (int)Math.Min(100, done * 100 / total);
                        if (percent != lastPercent)
                        {
                            lastPercent = percent;
                            progress.Report(percent);
                        }
                    }
                }
            }
            catch
            {
                // A partial zip must not be taken for a download next time (the file is closed by now).
                try
                {
                    File.Delete(zip); // Data written, updates: the download of an update.
                }
                catch (IOException)
                {
                }

                throw;
            }
        }

        var sha256 = hash.GetHashAndReset();
        // Security rule SR-49: An update is installed only when the release key's signature over the downloaded zip checks.
        if (!MatchesDigest(sha256, release.ZipDigest) || !ReleaseSigning.Verify(sha256, signature, publicKey))
        {
            File.Delete(zip); // Data written, updates: the download of an update.
            throw new InvalidOperationException("The downloaded zip is not the one the axKit release was signed with, so it was deleted and nothing was installed. Try again later; if it happens again, report it on GitHub.");
        }

        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, recursive: true); // Data written, updates: the download of an update.
        }

        // The bytes that were checked are the bytes that are extracted. The file is opened so that nothing can
        // write it, hashed once more as it stands on the disk, and extracted from that same open file.
        using (var checkedZip = new FileStream(zip, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            if (!SHA256.HashData(checkedZip).AsSpan().SequenceEqual(sha256))
            {
                checkedZip.Dispose();
                File.Delete(zip); // Data written, updates: the download of an update.
                throw new InvalidOperationException("The downloaded zip changed on the disk after it was checked, so it was deleted and nothing was installed. Try again; if it happens again, report it on GitHub.");
            }

            checkedZip.Position = 0;
            ZipFile.ExtractToDirectory(checkedZip, folder); // Data written, updates: the download of an update.
        }

        File.Delete(zip); // Data written, updates: the download of an update.
        if (!IsComplete(folder))
        {
            throw new InvalidOperationException("The downloaded zip does not contain a program file and install.ps1.");
        }

        // The signature covers the zip, not the number its release carries: an older
        // signed zip attached to a release named as newer would pass it, so the program inside says its own version.
        var program = Directory.GetFiles(folder, "*.exe").OrderBy(file => Path.GetFileName(file).Equals("AxKit.exe", StringComparison.OrdinalIgnoreCase) ? 0 : 1).First();
        // Security rule SR-49: An update is installed only when the release key's signature over the downloaded zip checks.
        if (VersionRefusal(UpdateCheck.ParseVersion(FileVersionInfo.GetVersionInfo(program).FileVersion ?? string.Empty), release.Version, running) is { } refusal)
        {
            Directory.Delete(folder, recursive: true); // Data written, updates: the download of an update.
            throw new InvalidOperationException(refusal);
        }

        return folder;
    }

    /// <summary>
    /// Why a downloaded program is not installed, or null (AX-3.4): its own version, read from the file after the
    /// signature held, must be the one its release names and newer than the one running. Otherwise a signed zip of an
    /// earlier release, offered under a newer number, would take the user back to a version with known faults.
    /// </summary>
    public static string? VersionRefusal(Version? inZip, Version named, string running)
    {
        const string end = " Nothing was installed. Try again later; if it happens again, report it on GitHub (docs/axKit/SPEC.md AX-3.4).";
        if (inZip is null)
        {
            return "The downloaded program does not say which version it is." + end;
        }

        var three = new Version(inZip.Major, inZip.Minor, Math.Max(0, inZip.Build));
        if (three != new Version(named.Major, named.Minor, Math.Max(0, named.Build)))
        {
            return $"The release is named {named.ToString(3)}, but the program in it is version {three.ToString(3)}." + end;
        }

        return UpdateCheck.ParseVersion(running) is { } now && three <= new Version(now.Major, now.Minor, Math.Max(0, now.Build))
            ? $"The downloaded program is version {three.ToString(3)}, which is not newer than the {running} that is running." + end
            : null;
    }

    /// <summary>
    /// Runs the downloaded version's install.ps1 in place, while this app keeps running (AX-2.8): the installer
    /// renames the running program file and copies the new one over it, and writes the shortcuts, menus and the
    /// Apps entry again. Every line the installer prints goes to <paramref name="lines"/> as it comes, for the
    /// progress bar; the result is the installer's exit code (0 when it succeeded) and everything it printed, for the
    /// log and the error notice. Its output also goes to <see cref="LogPath"/>.
    /// </summary>
    public static async Task<(int ExitCode, string Output)> InstallInPlaceAsync(string folder, IProgress<string>? lines)
    {
        var start = new ProcessStartInfo(SystemPrograms.PowerShell)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            WorkingDirectory = folder,
        };
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-ExecutionPolicy");
        start.ArgumentList.Add("Bypass");
        start.ArgumentList.Add("-File");
        start.ArgumentList.Add(Path.Combine(folder, "install.ps1"));
        start.ArgumentList.Add("-InPlace");
        start.ArgumentList.Add("-LogFile");
        start.ArgumentList.Add(LogPath);

        var output = new StringBuilder();
        // A run through axKit Tools the user was not asked about starts no program (ToolDoor); thrown as a refused start.
        ToolDoor.StartProgram();
        // Outside call, program, Windows: runs the downloaded version's install.ps1 in Windows PowerShell, by its full
        // path, to install the update for this user while the app keeps running (AX-2.8).
        using var process = Process.Start(start) ?? throw new InvalidOperationException("PowerShell could not be started.");
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null)
            {
                return;
            }

            lock (output)
            {
                output.AppendLine(e.Data);
            }

            lines?.Report(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
            {
                lock (output)
                {
                    output.AppendLine(e.Data);
                }
            }
        };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        await process.WaitForExitAsync().ConfigureAwait(false);
        // The synchronous wait flushes the last lines of the redirected output.
        process.WaitForExit();
        lock (output)
        {
            return (process.ExitCode, output.ToString().Trim());
        }
    }

    /// <summary>Starts the installed program file (the new version, after an update) with <paramref name="arguments"/>, from its own folder.</summary>
    public static void StartInstalled(IReadOnlyList<string> arguments)
    {
        var start = new ProcessStartInfo(AppPaths.InstalledExe)
        {
            UseShellExecute = false,
            WorkingDirectory = AppPaths.InstallFolder,
        };
        foreach (var argument in arguments)
        {
            start.ArgumentList.Add(argument);
        }

        try
        {
            // A run through axKit Tools the user was not asked about starts no program (ToolDoor); caught as a refused start.
            ToolDoor.StartProgram();
            // Outside call, program, axKit: starts the installed AxKit.exe again after an update, with the window's own
            // arguments, so that the user comes back to the same app (Update and restart).
            Process.Start(start)?.Dispose();
            // The arguments are the folder or file the window held: the log gets their number, never a path of the user's.
            Log.Info($"Started the installed {LogNames.File(AppPaths.InstalledExe)} with {arguments.Count} argument(s)");
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            // The program file is missing or blocked (quarantined, a policy): the window is closing and only the log can say.
            Log.Error($"The installed {LogNames.File(AppPaths.InstalledExe)} could not be started", ex);
        }
    }

    /// <summary>Whether the zip's SHA-256 is the one GitHub recorded ("sha256:&lt;hex&gt;"); true when GitHub gave none, the signature being the check that counts.</summary>
    public static bool MatchesDigest(byte[] sha256, string? digest) =>
        digest is null || !digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
        || string.Equals(Convert.ToHexString(sha256), digest["sha256:".Length..], StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A download is complete when it has install.ps1 and a program file. The program file is not named: the
    /// installer knows what to install, and 1.7.0 relied on this to update into axKit (docs/axKit/SPEC.md B-6).
    /// </summary>
    private static bool IsComplete(string folder) =>
        File.Exists(Path.Combine(folder, "install.ps1")) && Directory.Exists(folder) && Directory.GetFiles(folder, "*.exe").Length > 0;
}
