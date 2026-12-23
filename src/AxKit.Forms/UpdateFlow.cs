using AxKit.Core;
using AxKit.Core.Updates;

namespace AxKit.Forms;

/// <summary>
/// The updates of a window (AX-3): the check, the offer in a notice and in the Help menu, the install in place, the
/// restart. A window holds one of these (the members of <c>AxKitForm.Updates.cs</c> call it); it holds what the last
/// check found and what an install left to do, and asks of the window its notices, its announcements, the Help menu's
/// two update items and the hooks an app fills in.
/// </summary>
internal sealed class UpdateFlow
{
    private readonly AxKitForm _form;
    private ReleaseInfo? _update;
    private bool _busy;

    /// <summary>After Update and restart: how the installed new version is started when this window closes; null when nothing is to start.</summary>
    private string[]? _restartArguments;

    public UpdateFlow(AxKitForm form)
    {
        _form = form;
    }

    /// <summary>What the last check found, for About, Version: "not checked yet", "checking...", "axKit 3.5.0 (newer than this one)"; the Help menu reads it.</summary>
    public string LatestReleaseState { get; private set; } = "not checked yet";

    /// <summary>Update and restart was chosen and the update is installed: the new version starts when the window closes.</summary>
    public bool RestartPending => _restartArguments is not null;

    /// <summary>The update is installed and the window is closing for it (AX-3.2): a window that otherwise hides on closing (axStart) closes.</summary>
    public bool ClosingForUpdate { get; private set; }

    /// <summary>
    /// AX-3: asks GitHub for the latest release, every time. The state for About, Version is set first; then one
    /// thing is shown: a newer release in a notice (unprompted at startup, or said as "in the Help menu" while a notice
    /// is up), the newest version or a failure when the check was manual (axKit → Check for updates), nothing otherwise.
    /// </summary>
    public async void CheckForUpdates(bool manual)
    {
        // Under the run's guard (ProgramInstall.RefusedInRun) the window asks GitHub nothing: the check the user chose is
        // refused in words, logged as an error, which fails the run; the one at start is left out without a word.
        if (ProgramInstall.RefusedInRun())
        {
            if (manual)
            {
                RefuseInRun(ProgramInstall.UpdateNotCheckedInRun);
            }

            return;
        }

        if (_busy)
        {
            return;
        }

        SetUpdateBusy(true);
        LatestReleaseState = "checking...";
        ReleaseInfo? release;
        try
        {
            using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            release = await Updater.CheckAsync(cancellation.Token);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or InvalidOperationException)
        {
            Log.Error("The update check failed", ex);
            LatestReleaseState = "unknown, GitHub could not be reached";
            SetUpdateBusy(false);
            if (manual && !_form.IsDisposed)
            {
                _form.ShowNotice(new Notice("Check for updates",
                    $"GitHub could not be reached: {ex.Message}\n" +
                    (PackageIdentity.IsPackaged ? "This copy of axKit comes from the Microsoft Store, which installs its updates by itself; this check only asks GitHub for the newest version.\n" : string.Empty) +
                    $"The releases page: {UpdateCheck.ReleasesPage}",
                [
                    new OverlayChoice("&Open releases page", () => _form.OpenUrl(UpdateCheck.ReleasesPage), StaysOpen: true),
                    OverlayChoice.Close,
                ]));
            }

            return;
        }

        SetUpdateBusy(false);
        if (_form.IsDisposed)
        {
            return;
        }

        // A check answers for itself: an update known from an earlier one is replaced, or gone.
        _update = null;
        _form.ShowUpdateItem(null);
        var newer = release is not null && UpdateCheck.IsNewer(release, BundleInfo.Version);
        var version = release?.Version.ToString(3);
        LatestReleaseState = release is null ? "none published yet"
            : newer ? $"axKit {version} (newer than this one)"
            : release.Version == UpdateCheck.ParseVersion(BundleInfo.Version) ? $"axKit {version} (this version)"
            : $"axKit {version} (older than this build)";
        if (PackageIdentity.IsPackaged)
        {
            // AX-13.3: the Store's copy downloads and installs nothing itself; the Microsoft Store does, by itself, and
            // its page shows Update as soon as it has the release. Only a manual check shows anything.
            if (manual)
            {
                ShowStoreUpdateNotice(release, newer);
            }

            return;
        }

        if (newer)
        {
            _update = release;
            _form.ShowUpdateItem($"Update &to axKit {version}...");
            Log.Info($"Update available: {release!.Tag}, zip {release.ZipUrl ?? "missing"}");
            if (!manual)
            {
                _form.NoteUpdate($"axKit {version} is available. Help, Update to axKit {version}.");
            }
        }

        if (newer && (manual || !_form.NoticeOpen))
        {
            // At startup the notice opens by itself: Enter and Escape both keep this version (Later); an install is a button of its own.
            ShowUpdateNotice(release!, chime: !manual);
        }
        else if (newer)
        {
            _form.Announce($"Update {version} in the Help menu", false);
        }
        else if (manual)
        {
            _form.ShowNotice(Notice.Plain("Check for updates",
                $"You have the newest version, axKit {BundleInfo.Version}.\n" +
                (release is null ? "No release is published yet.\n" : string.Empty) +
                $"Releases: {UpdateCheck.ReleasesPage}"));
        }
    }

    /// <summary>
    /// The Store's copy's answer to Check for updates (AX-13.3): what GitHub has against this version, that the Microsoft
    /// Store installs it by itself, and the Store page to open for it now; the release page as well when there is a release.
    /// </summary>
    private void ShowStoreUpdateNotice(ReleaseInfo? release, bool newer)
    {
        var version = release?.Version.ToString(3);
        var text = newer
            ? $"You have axKit {BundleInfo.Version}. axKit {version} is out.\n" +
              "This copy of axKit comes from the Microsoft Store, which installs its updates by itself, usually within a day of a release, with nothing to press. " +
              "To have it now, open axKit in the Microsoft Store and press Update there once the Store shows it.\n\n" +
              (release!.Notes.Length > 0 ? release.Notes + "\n\n" : string.Empty) +
              $"Releases: {UpdateCheck.ReleasesPage}"
            : $"You have the newest version, axKit {BundleInfo.Version}.\n" +
              (release is null ? "No release is published yet.\n" : string.Empty) +
              "This copy of axKit comes from the Microsoft Store, which keeps it current by itself.\n" +
              $"Releases: {UpdateCheck.ReleasesPage}";
        List<OverlayChoice> choices = [new OverlayChoice("Open axKit in the Microsoft &Store", OpenStorePage, StaysOpen: true)];
        if (release is not null)
        {
            choices.Add(ReleasePageChoice(release));
        }

        choices.Add(OverlayChoice.Close);
        _form.ShowNotice(new Notice("Check for updates", text, [.. choices]));
    }

    /// <summary>axKit's page in the Microsoft Store app (<see cref="StoreListing.PageUri"/>), where Update appears when the Store has a newer version.</summary>
    private void OpenStorePage()
    {
        // A run through axKit Tools the user was not asked about starts no program; the door says why (ToolDoor).
        if (ToolDoor.Check(Door.StartProgram) is not null)
        {
            return;
        }

        try
        {
            // Outside call, program, Windows: opens axKit's page in the Microsoft Store app through the Windows shell (the
            // ms-windows-store: address), from the Store's copy's Check for updates (AX-13.3); axKit downloads nothing.
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(StoreListing.PageUri) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            Log.Error("The Microsoft Store page could not be opened", ex);
            _form.Announce("The Microsoft Store could not be opened", true);
        }
    }

    /// <summary>axKit → Update to axKit n: the notice for the release the last check found.</summary>
    public void OfferKnownUpdate()
    {
        if (_update is { } known)
        {
            ShowUpdateNotice(known);
        }
    }

    /// <summary>While a check or an install runs, the two update items of the Help menu are disabled, so that neither starts twice.</summary>
    private void SetUpdateBusy(bool busy)
    {
        _busy = busy;
        if (!_form.IsDisposed)
        {
            _form.EnableUpdateItems(!busy);
        }
    }

    /// <summary>The button that opens a release on GitHub and leaves the notice open.</summary>
    private OverlayChoice ReleasePageChoice(ReleaseInfo release) => new("&Open release page", () => _form.OpenUrl(release.PageUrl), StaysOpen: true);

    /// <summary>
    /// A refusal under the run's guard (<see cref="ProgramInstall.RefusedInRun()"/>): the sentence logged as an error and
    /// said; nothing is downloaded, run or shown, and the window stays as it was.
    /// </summary>
    private void RefuseInRun(string sentence)
    {
        Log.Error(sentence);
        _form.Announce(sentence, true);
    }

    /// <summary>The install of the release whose terms the user accepted; its first step keeps the acceptance (AX-11.7). Under the run's guard, neither.</summary>
    private void AcceptAndInstall(ReleaseInfo release, bool restart)
    {
        if (ProgramInstall.RefusedInRun())
        {
            RefuseInRun(ProgramInstall.UpdateNotInstalledInRun);
            return;
        }

        InstallUpdate(release, restart);
    }

    /// <summary>
    /// The release notes with I accept all terms, install and restart (or close), Open release page and Later. The
    /// notice always arrives by itself, after the answer of a request came, and holds its keys for a moment. Later is
    /// the answer of Enter and of Escape, so that one Enter never installs (the maintainer's decision of 2026-12-22,
    /// "Yes, start on the other answer"; <c>RefusingDefaultTests</c>); an install is chosen by its own button or its letter with Alt.
    /// <paramref name="chime"/> when the check at startup found it; after the user's own check it comes without the chime.
    /// </summary>
    private void ShowUpdateNotice(ReleaseInfo release, bool chime = false)
    {
        // Under the run's guard no question leads to an install: refused before the notice.
        if (ProgramInstall.RefusedInRun())
        {
            RefuseInRun(ProgramInstall.UpdateNotInstalledInRun);
            return;
        }

        var version = release.Version.ToString(3);
        var size = release.ZipSize > 0 ? $" The download is {release.ZipSize / (1024.0 * 1024.0):0} MB." : string.Empty;
        // AX-11.7: installing means accepting the release's terms, said first and in the buttons' own words.
        var text =
            $"You have axKit {BundleInfo.Version}. axKit {version} is available.\n" +
            $"A reminder: installing means you accept axKit {version}'s licence and NOTICE.md, linked in the notes below.\n\n" +
            (release.Notes.Length > 0 ? release.Notes + "\n\n" : string.Empty) +
            $"I accept all terms, install and restart downloads the new version, {_form.RestartText()}. I accept all terms, install and close installs without starting it again. " +
            $"A progress bar shows the download.{size}\n" +
            "Later keeps this version; the Help menu offers the update again.";
        _form.ShowNotice(new Notice($"Update to axKit {version}", text,
        [
            new OverlayChoice("I &accept all terms, install and restart", () => AcceptAndInstall(release, restart: true)),
            new OverlayChoice("I accept all terms, install and &close", () => AcceptAndInstall(release, restart: false)),
            ReleasePageChoice(release),
            new OverlayChoice("&Later", IsDefault: true, IsCancel: true),
        ])
        {
            Silent = !chime,
        }.ByItself());
    }

    /// <summary>
    /// Update and restart, or Update and close: downloads the release and installs it in place behind one notice with
    /// one progress bar (the download up to 80 percent, the installer's steps to 100; Cancel stops the download, not
    /// the install), then closes the window; on the way out, the window's OnFormClosing starts the installed new
    /// version (<see cref="StartInstalledVersion"/>) when <paramref name="restart"/> was chosen (AX-3.2).
    /// </summary>
    private async void InstallUpdate(ReleaseInfo release, bool restart)
    {
        if (_busy)
        {
            return;
        }

        SetUpdateBusy(true);
        var version = release.Version.ToString(3);
        var size = release.ZipSize > 0 ? $" ({release.ZipSize / (1024.0 * 1024.0):0} MB)" : string.Empty;
        _form.NoteUpdate($"Updating to axKit {version}...");
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMinutes(10));
        var cancelled = false;
        var installing = false;
        var ended = false;
        _form.ShowNotice(new Notice($"Updating to axKit {version}",
            $"The new version is downloaded{size} and installed; the progress bar shows how far it is. Cancel during the download keeps this version.",
        [
            new OverlayChoice("&Cancel", () =>
            {
                if (installing)
                {
                    _form.Announce("Installing, this cannot be cancelled now", true);
                    return;
                }

                cancelled = true;
                cancellation.Cancel();
                _form.CloseNotice(null);
            }, IsDefault: true, IsCancel: true, StaysOpen: true),
        ])
        {
            Progress = true,
            // Covered by another notice, it comes back when that one is answered, unless the update ended meanwhile.
            StillWanted = () => !ended,
        });
        try
        {
            // The acceptance of the release's terms (AX-11.7), written off the window's thread (root rule 3) with the
            // progress notice already up and the update's items off, before anything is downloaded: the install ends
            // this program, and the acceptance is in the file long before. One the file did not take is logged by
            // the write itself, and the install goes on, as it always did.
            await Task.Run(() => Consent.Record(AppPaths.ConsentFile, Consent.UpdateApp, $"axKit {version}", BundleInfo.Version, DateTime.Now));
            var folder = await Updater.DownloadAsync(release, cancellation.Token, new Progress<int>(percent => _form.Overlay.SetProgress(percent * 80 / 100)));
            // Cancel pressed while the zip was being unpacked, which the download does not watch the token for.
            cancellation.Token.ThrowIfCancellationRequested();
            if (_form.IsDisposed)
            {
                return;
            }

            installing = true;
            _form.Overlay.SetProgress(80);
            _form.Announce("Downloaded. Installing", true);
            var step = 80;
            var result = await Updater.InstallInPlaceAsync(folder, new Progress<string>(_ => _form.Overlay.SetProgress(step = Math.Min(99, step + 3))));
            if (_form.IsDisposed)
            {
                return;
            }

            if (result.ExitCode != 0)
            {
                Log.Error($"The installer failed with code {result.ExitCode}:\r\n{result.Output}");
                _form.NoteUpdate($"The installation of axKit {version} failed. This version keeps running.");
                ShowUpdateFailure(release, "The installer failed; this version keeps running.",
                    $"The installer ended with exit code {result.ExitCode}. What it printed:\n{result.Output}");
                return;
            }

            _form.Overlay.SetProgress(100);
            _restartArguments = restart ? [.. _form.ArgumentsForRestart()] : null;
            Log.Info($"Update {release.Tag} installed in place; restart: {restart}");
            _form.NoteUpdate(restart
                ? $"axKit {version} installed. {_form.AppName} closes now and starts again."
                : $"axKit {version} installed. {_form.AppName} closes now; the next start is the new version.");
            _form.Announce(restart ? "Installed. Restarting" : "Installed. Closing", true);
            ClosingForUpdate = true;
            _form.Close();
        }
        catch (OperationCanceledException) when (cancelled && !_form.IsDisposed)
        {
            _form.NoteUpdate($"The download of axKit {version} was cancelled.");
            _form.Announce("Update cancelled", true);
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            // InvalidDataException: a download that is not a zip; OperationCanceledException here: the ten minutes
            // ran out; Win32Exception: PowerShell could not be started for the installer (a policy).
            Log.Error("The update failed", ex);
            if (!_form.IsDisposed)
            {
                _form.NoteUpdate($"The update to axKit {version} failed: {ex.Message}");
                ShowUpdateFailure(release, $"The update failed: {ex.Message}\nThis version keeps running.",
                    $"{ex.GetType().Name}: {ex.Message}{(ex.InnerException is { } inner ? $"\nCaused by {inner.GetType().Name}: {inner.Message}" : string.Empty)}");
            }
        }
        finally
        {
            ended = true;
            SetUpdateBusy(false);
        }
    }

    /// <summary>
    /// A failed update's notice (AX-3.6): what failed, then the details to send, with Copy details, Open release page
    /// and Close. The details (<see cref="Updater.FailureDetails"/>) are the versions, Windows' version and what went
    /// wrong (the installer's output, or the error), generic, with nothing that names the user; the log keeps the whole text.
    /// </summary>
    private void ShowUpdateFailure(ReleaseInfo release, string summary, string what)
    {
        var version = release.Version.ToString(3);
        var details = Updater.FailureDetails(BundleInfo.Version, version, _form.AppName, what);
        _form.ShowNotice(new Notice($"Update to axKit {version}",
            $"{summary}\n\nYou can download the zip from the release page and run install.cmd yourself. Copy details puts the lines below on the clipboard, with your account's name and folders left out, to send with a report.\n\n{details}",
        [
            new OverlayChoice("Copy &details", () => CopyUpdateDetails(details), StaysOpen: true),
            ReleasePageChoice(release),
            OverlayChoice.Close,
        ]));
    }

    private void CopyUpdateDetails(string details)
    {
        try
        {
            AxClipboard.SetText(details.Replace("\n", "\r\n"));
            _form.Announce("Copied the details", true);
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException or InvalidOperationException)
        {
            _form.Announce("The clipboard is busy; try again", true);
        }
    }

    /// <summary>On the way out after Update and restart (AX-3.2): the new version starts on what this window held as this process ends.</summary>
    public void StartInstalledVersion()
    {
        if (_restartArguments is { } restart)
        {
            Updater.StartInstalled(restart);
        }
    }

    /// <summary>Keep working after Update and restart: the update is installed already; this window stays, and the new version comes with the next start.</summary>
    public void KeepWorkingAfterUpdate()
    {
        if (_restartArguments is null)
        {
            return;
        }

        _restartArguments = null;
        _form.Announce($"Update installed. It starts with the next {_form.AppName}", true);
    }
}
