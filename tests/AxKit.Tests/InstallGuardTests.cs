using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// Where the run's guard over installs and updates sits (docs/axKit/SPEC.md AX-2.9 and AX-3; docs/axKit/automation.md,
/// "The guard"): Install it now and the update flow ask <see cref="ProgramInstall.RefusedInRun()"/> before any question
/// that leads to an install, before anything is downloaded and before anything is started. No window can be made to
/// run under the variable in a unit test without running a real installer when the guard is missing, so the windows'
/// sources are read, the last resort. They show that the check stands before those calls in the methods named, never
/// that it decides rightly (that is <c>ProgramInstallTests</c>), nor a new way to an installer written in another
/// file or method than these.
/// </summary>
[Trait("Holds", "trust")]
public sealed class InstallGuardTests
{
    private const string Guard = "ProgramInstall.RefusedInRun()";

    /// <summary>A member of a file under src, its comments taken out.</summary>
    private static string Member(string file, string signature) =>
        Regex.Replace(SourceTexts.Member(file, signature, bodyOnly: true), @"//[^\n]*", string.Empty);

    /// <summary>A file under src, its comments taken out.</summary>
    private static string Source(string file) =>
        Regex.Replace(File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), file.Replace('/', Path.DirectorySeparatorChar))), @"//[^\n]*", string.Empty);

    private static int Count(string text, string call) => text.Split(call).Length - 1;

    /// <summary>The guard comes first, and before each of <paramref name="calls"/> that the body holds.</summary>
    private static void GuardBefore(string body, string where, params string[] calls)
    {
        var guard = body.IndexOf(Guard, StringComparison.Ordinal);
        Assert.True(guard >= 0, $"{where} asks {Guard}.");
        foreach (var call in calls)
        {
            var at = body.IndexOf(call, StringComparison.Ordinal);
            Assert.True(at < 0 || guard < at, $"{where} asks {Guard} before {call}");
        }
    }

    [Fact]
    public void Install_it_now_asks_the_guard_before_the_consent_and_before_anything_starts()
    {
        const string file = "src/AxKit.Forms/ProgramInstaller.cs";
        var install = Member(file, "public void InstallProgram(");
        GuardBefore(install, "InstallProgram", "HasConsent(", "StartInfo()", "OpenUrl(", "ShowNotice(", "RunInstallerAsync(");
        Assert.Contains("RunInstallerAsync(", install, StringComparison.Ordinal);

        // The installer's process is started in RunInstallerAsync alone, which InstallProgram alone calls.
        var source = Source(file);
        Assert.Equal(2, Count(source, "RunInstallerAsync("));
        Assert.Equal(1, Count(source, "Process.Start("));
        Assert.Contains("Process.Start(", Member(file, "private static async Task<(int? ExitCode, string LastLine)> RunInstallerAsync("), StringComparison.Ordinal);
    }

    [Fact]
    public void The_update_flow_asks_the_guard_before_the_check_the_question_the_consent_and_the_install()
    {
        const string file = "src/AxKit.Forms/UpdateFlow.cs";
        GuardBefore(Member(file, "public async void CheckForUpdates(bool manual)"), "CheckForUpdates", "Updater.CheckAsync(", "ShowUpdateNotice(");
        GuardBefore(Member(file, "private void ShowUpdateNotice(ReleaseInfo release"), "ShowUpdateNotice", "ShowNotice(");
        GuardBefore(Member(file, "private void AcceptAndInstall(ReleaseInfo release, bool restart)"), "AcceptAndInstall", "Consent.Record(", "InstallUpdate(");

        // The download and the installer are in InstallUpdate alone, which AcceptAndInstall alone calls.
        var source = Source(file);
        Assert.Equal(2, Count(source, "InstallUpdate("));
        Assert.Equal(1, Count(source, "Updater.DownloadAsync("));
        Assert.Equal(1, Count(source, "Updater.InstallInPlaceAsync("));
        var install = Member(file, "private async void InstallUpdate(ReleaseInfo release, bool restart)");
        Assert.Contains("Updater.DownloadAsync(", install, StringComparison.Ordinal);
        Assert.Contains("Updater.InstallInPlaceAsync(", install, StringComparison.Ordinal);
    }

    [Fact]
    public void Every_refusal_under_the_guard_names_the_variable_and_is_in_the_one_list()
    {
        string[] own = [ProgramInstall.NotInRun, ProgramInstall.UpdateNotInstalledInRun, ProgramInstall.UpdateNotCheckedInRun];
        foreach (var sentence in own)
        {
            Assert.Contains(AutomationEnvironment.NoRealClaudeVariable, sentence, StringComparison.Ordinal);
            Assert.Contains(sentence, AutomationEnvironment.GuardRefusals);
        }

        Assert.Contains(ClaudeCodeProgram.NotInRun, AutomationEnvironment.GuardRefusals);
        Assert.Equal(AutomationEnvironment.GuardRefusals.Count, AutomationEnvironment.GuardRefusals.Distinct(StringComparer.Ordinal).Count());
    }
}
