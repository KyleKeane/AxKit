using System.Diagnostics;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The installer's and the package's use of the names an app had before (docs/axKit/SPEC.md AX-1.1a; the second look
/// at the rename of axClaude, L12): <c>install.ps1</c> read off its source, as <see cref="HookTests"/> reads the hooks,
/// and <c>tools/make-manifest.ps1</c> run by Windows PowerShell on a listing in a temporary folder, as
/// <see cref="ItemScriptTests"/> runs the item scripts.
/// </summary>
public sealed class InstallScriptTests
{
    /// <summary>
    /// install.ps1 writes a command under each former name that keeps one (formerCommands) and removes the Start entry
    /// of every former name (formerNames); both are among the places a removal and a fresh install take away.
    /// </summary>
    [Fact]
    public void The_installer_keeps_the_former_commands_and_removes_the_former_Start_entries()
    {
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "install.ps1"));
        Assert.Contains("$app.FormerNames = @($entry.formerNames | Where-Object { $_ })", script, StringComparison.Ordinal);
        Assert.Contains("$app.FormerCommands = @($entry.formerCommands | Where-Object { $_ })", script, StringComparison.Ordinal);
        Assert.Contains("$app.FormerShims = @($app.FormerCommands | ForEach-Object { Join-Path $bin ($_ + '.cmd') })", script, StringComparison.Ordinal);
        Assert.Contains("$app.FormerStarts = @($app.FormerNames | ForEach-Object {", script, StringComparison.Ordinal);

        // The commands are written beside the app's own, with the app's present verb.
        Assert.Contains("foreach ($shim in @($app.Shim) + $app.FormerShims) {", script, StringComparison.Ordinal);
        // The Start entries of the names before are removed at every install with a Start menu.
        Assert.Contains("foreach ($former in $app.FormerStarts) { Remove-Item -LiteralPath $former", script, StringComparison.Ordinal);

        // Both are among the places removed on uninstall and before a fresh install.
        var at = script.IndexOf("$places = ", StringComparison.Ordinal);
        Assert.True(at > 0, "install.ps1 has no $places");
        var places = script[at..script.IndexOf("$earlierPlaces", at, StringComparison.Ordinal)];
        Assert.Contains("$_.FormerShims", places, StringComparison.Ordinal);
        Assert.Contains("$_.FormerStarts", places, StringComparison.Ordinal);

        // Windows PowerShell 5.1 reads a script without a byte order mark as ANSI: the script stays ASCII.
        Assert.DoesNotContain(script, c => c > 127);
    }

    /// <summary>
    /// The package written from a listing keeps an alias under each former name that keeps a command (axClaude.exe once
    /// the window of Claude Code is called axChatCloud) and none under a former name that does not (axDescribe.exe).
    /// </summary>
    [Fact]
    public void The_manifest_holds_the_alias_of_a_former_command_and_no_other_former_name()
    {
        var listing = JsonNode.Parse(Dispatch.ListingJson())!.AsArray();
        // The listing as it will be after the shown name changes: the app called axChatCloud, its name before kept.
        var chatCloud = listing.Single(node => (string)node!["verb"]! == Dispatch.AxChatCloud)!;
        chatCloud["name"] = "axChatCloud";
        chatCloud["title"] = "axChatCloud, access layer for Claude Code";
        chatCloud["formerNames"] = new JsonArray("axClaude");
        chatCloud["formerCommands"] = new JsonArray("axClaude");

        using var temp = new TempFolder("axkit-manifest");
        var apps = temp.File("apps.json", listing.ToJsonString());
        var manifest = Path.Combine(temp.Path, "AppxManifest.xml");
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "make-manifest.ps1"), "-Apps", apps, "-Out", manifest, "-Version", "1.2.3" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], TimeSpan.FromSeconds(60));
        Assert.False(result.TimedOut, "make-manifest.ps1 did not end");
        Assert.True(result.ExitCode == 0, result.Error + result.Printed);

        var text = File.ReadAllText(manifest);
        Assert.Contains("<uap5:ExecutionAlias Alias=\"axChatCloud.exe\" />", text, StringComparison.Ordinal);
        Assert.Contains("<uap5:ExecutionAlias Alias=\"axClaude.exe\" />", text, StringComparison.Ordinal);
        Assert.Contains("<uap5:ExecutionAlias Alias=\"axHelp.exe\" />", text, StringComparison.Ordinal);
        Assert.DoesNotContain("axDescribe", text, StringComparison.OrdinalIgnoreCase);
    }
}
