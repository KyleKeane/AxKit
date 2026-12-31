using System.Diagnostics;
using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.TestShared;

namespace AxKit.Tests;

/// <summary>
/// The installer's and the package's commands and entries, by the apps' names alone (docs/axKit/SPEC.md AX-1.1a, the
/// fresh start of the names of 7): <c>install.ps1</c> read off its source, as <see cref="HookTests"/> reads the hooks,
/// and <c>tools/make-manifest.ps1</c> run by Windows PowerShell on a listing in a temporary folder, as
/// <see cref="ItemScriptTests"/> runs the item scripts.
/// </summary>
[Trait("Holds", "release")]
public sealed class InstallScriptTests
{
    /// <summary>
    /// install.ps1 writes one console command per app, by its name, with its verb, and no command or Start entry under
    /// a name an app had before; its background apps are told by their present verbs.
    /// </summary>
    [Fact]
    public void The_installer_writes_each_apps_command_by_its_name_alone()
    {
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "install.ps1"));
        Assert.Contains("Set-Content -Path $app.Shim -Value @('@echo off', \"`\"$exe`\" $($app.Verb) %*\") -Encoding ascii", script, StringComparison.Ordinal);
        Assert.DoesNotContain("Former", script, StringComparison.Ordinal);
        Assert.DoesNotContain("formerNames", script, StringComparison.Ordinal);
        Assert.DoesNotContain("formerCommands", script, StringComparison.Ordinal);
        foreach (var verb in new[] { Dispatch.AxOpen, Dispatch.AxClipboard, Dispatch.AxHelp })
        {
            Assert.Contains($"@{{ Verb = '{verb}'; Name = '{Dispatch.Of(verb).Name}';", script, StringComparison.Ordinal);
        }

        // Windows PowerShell 5.1 reads a script without a byte order mark as ANSI: the script stays ASCII.
        Assert.DoesNotContain(script, c => c > 127);
    }

    /// <summary>
    /// What an install clears of the names before (AX-2.6): the Start entries, the console commands, the ProgIDs with
    /// their Open with values and the sign-in values of the five names of before 2026-12-30, the Start entries and console command of axClaude,
    /// what axDescribe left, and Axit's, each written out in install.ps1. The lists are taken out of the script by PowerShell's own parser and built with no app at all, so
    /// that none is made from today's names; nothing of the registry or the user's folders is read.
    /// </summary>
    [Fact]
    public void The_installer_clears_what_the_names_before_left_from_its_own_lists()
    {
        using var temp = new TempFolder("axkit-install-names");
        var lines = ProbeLines(temp, NamesProbe);

        string[] before = ["axStart", "axTask", "axAutomate", "axClip", "axPreview"];
        Assert.All(before, name => Assert.Contains($@"place={temp.Path}\Programs\axKit {name}.lnk", lines));
        Assert.All(before.Append("axClaude").Append("axDescribe"), name => Assert.Contains($@"place={temp.Path}\bin\{name}.cmd", lines));
        string[] merged = ["axClaude", "axClaude, access layer for Claude Code", "axDescribe", "axDescribe, access layer for Claude Code"];
        Assert.All(merged, name => Assert.Contains($@"place={temp.Path}\Programs\axKit {name}.lnk", lines));
        Assert.Contains(@"place=HKCU:\Software\Classes\AxKit.axPreview", lines);
        Assert.Contains("open=AxKit.axPreview *", lines);
        Assert.Equal(["run=Axit axStart", "run=Axit axClip", "run=AxKit axStart", "run=AxKit axClip", "run=AxKit axDescribe"], lines.Where(line => line.StartsWith("run=", StringComparison.Ordinal)));

        // Axit's: the apps of 4.0.0 by the names they had then, whatever they are called now.
        string[] axit =
        [
            "axClaude", "axClaude, access layer for Claude Code", "axTerminal", "axTerminal, access layer for your shell", "axGIT", "axGIT, access layer for Git",
            "axPass", "axPass, access layer for KeePassXC", "axFile", "axDown", "axJSON", "axPreview", "axMedia", "axTask", "axStart", "axClip", "axCalc", "axProcess",
        ];
        Assert.All(axit, name => Assert.Contains($@"place={temp.Path}\Programs\Axit {name}.lnk", lines));
        foreach (var progId in new[] { "Axit.axDown", "Axit.axJSON", "Axit.axPreview", "Axit.axMedia", "Axit.axPass" })
        {
            Assert.Contains(@"place=HKCU:\Software\Classes\" + progId, lines);
            Assert.Contains(lines, line => line.StartsWith("open=" + progId + " ", StringComparison.Ordinal));
        }

        Assert.Contains("open=Axit.axPreview * .txt .md .markdown .log .json", lines);

        // Nothing an app of today has: neither its entries by name nor its ProgID.
        foreach (var app in Dispatch.Apps)
        {
            Assert.DoesNotContain($@"place={temp.Path}\Programs\axKit {app.Title}.lnk", lines, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain($@"place={temp.Path}\bin\{app.Name}.cmd", lines, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain(@"place=HKCU:\Software\Classes\AxKit." + app.Name, lines, StringComparer.OrdinalIgnoreCase);
            Assert.DoesNotContain("run=AxKit " + app.Name, lines, StringComparer.OrdinalIgnoreCase);
        }

        // Both ways through the script use the lists: the removal of an installation, and the update in place.
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "install.ps1"));
        Assert.Contains("    @($earlier | ForEach-Object { $_.Target }) + $earlierPlaces", script, StringComparison.Ordinal);
        Assert.Contains("foreach ($item in @($earlier | ForEach-Object { $_.Target }) + $earlierPlaces) {", script, StringComparison.Ordinal);
        Assert.Contains("\"AxKit $($_.Name)\" }) + $earlierRunValues) {", script, StringComparison.Ordinal);
        Assert.Contains("foreach ($value in $earlierRunValues) {", script, StringComparison.Ordinal);
    }

    /// <summary>
    /// An install stops the background copies it replaces, today's and those started under the verbs of before (start,
    /// clip, describe), only when they run from the installed folder or an earlier name's; a copy from another folder,
    /// a window that is no background app and another program with the same words stay, and none of the old ones is
    /// started again. Stop-Background and its tables are taken out of install.ps1 and run on processes the probe makes
    /// up: the functions that read and stop processes are the probe's own, so no process of the computer is read or stopped.
    /// </summary>
    [Fact]
    public void An_install_stops_the_background_copies_of_the_old_verbs_from_its_own_folders_alone()
    {
        using var temp = new TempFolder("axkit-install-background");
        var lines = ProbeLines(temp, BackgroundProbe);
        Assert.Equal(["stopped=1", "stopped=2", "stopped=3", "stopped=4", "stopped=5"], lines.Where(line => line.StartsWith("stopped=", StringComparison.Ordinal)).Order(StringComparer.Ordinal));
        Assert.Equal(2, lines.Count(line => line.StartsWith("A copy of axStart from another folder is running and was left alone", StringComparison.Ordinal)) + lines.Count(line => line.StartsWith("A copy of axClip from another folder is running and was left alone", StringComparison.Ordinal)));
        Assert.Contains("Stopped axStart, the former launcher, for the installation", lines);

        // Started again: today's alone.
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "install.ps1"));
        var starting = script[script.IndexOf("function Start-Background {", StringComparison.Ordinal)..script.IndexOf("function Test-Running {", StringComparison.Ordinal)];
        Assert.Contains("foreach ($app in $background) {", starting, StringComparison.Ordinal);
        Assert.DoesNotContain("$oldBackground", starting, StringComparison.Ordinal);
    }

    /// <summary>What a probe of install.ps1 printed, run by Windows PowerShell with the script's path and a folder of the test's own.</summary>
    private static List<string> ProbeLines(TempFolder temp, string text)
    {
        var probe = temp.File("probe.ps1", text);
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", probe, "-Install", Path.Combine(SourceTexts.RepositoryRoot(), "install.ps1"), "-Root", temp.Path })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the probe of install.ps1 did not end");
        Assert.True(result.ExitCode == 0, result.Error + result.Printed);
        return result.Printed.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Length > 0).ToList();
    }

    /// <summary>The probe of Stop-Background: its tables and itself taken out of install.ps1, the processes made up, and the functions that would stop one printing its number.</summary>
    private const string BackgroundProbe = """
        param([string]$Install, [string]$Root)
        $ErrorActionPreference = 'Stop'
        $target = Join-Path $Root 'AxKit'
        $axit = Join-Path $Root 'Axit'
        $other = Join-Path $Root 'Other'
        $earlier = @(@{ Target = $axit })
        function Say([string]$text) { Write-Output $text }
        function New-Row([int]$id, [string]$folder, [string]$file, [string]$words) {
            $path = Join-Path $folder $file
            [pscustomobject]@{ ProcessId = $id; ExecutablePath = $path; CommandLine = "`"$path`" $words" }
        }
        function Get-CimInstance {
            New-Row 1 $target 'AxKit.exe' 'start --hidden'
            New-Row 2 $target 'AxKit.exe' 'clip --hidden'
            New-Row 3 $target 'AxKit.exe' 'describe --hidden'
            New-Row 4 $axit 'Axit.exe' 'start --hidden'
            New-Row 5 $target 'AxKit.exe' 'clipboard --hidden'
            New-Row 6 $other 'AxKit.exe' 'start --hidden'
            New-Row 7 $other 'AxKit.exe' 'clip --hidden'
            New-Row 8 $target 'AxKit.exe' 'down start'
            New-Row 9 $target 'AxKit.exe' 'started'
        }
        function Stop-Process { param($Id, [switch]$Force) Write-Host "stopped=$Id" }
        function Wait-Process { param($Id, $Timeout) }
        $tree = [System.Management.Automation.Language.Parser]::ParseFile($Install, [ref]$null, [ref]$null)
        $names = @('$background', '$oldBackground')
        foreach ($statement in $tree.EndBlock.Statements) {
            if ($statement -is [System.Management.Automation.Language.AssignmentStatementAst] -and $names -contains $statement.Left.Extent.Text) { . ([scriptblock]::Create($statement.Extent.Text)) }
            if ($statement -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $statement.Name -eq 'Stop-Background') { . ([scriptblock]::Create($statement.Extent.Text)) }
        }
        Stop-Background
        """;

    /// <summary>The probe of the names' lists: the assignments of install.ps1 that make them and Remove-OldOpenWith, run alone with folders of the test's own, no app, and the registry's removal replaced by a line.</summary>
    private const string NamesProbe = """
        param([string]$Install, [string]$Root)
        $ErrorActionPreference = 'Stop'
        $tree = [System.Management.Automation.Language.Parser]::ParseFile($Install, [ref]$null, [ref]$null)
        $apps = @()
        $programs = Join-Path $Root 'Programs'
        $bin = Join-Path $Root 'bin'
        $classes = 'HKCU:\Software\Classes'
        $names = @('$earlier', '$renamed', '$oldOpenWith', '$leftApps', '$earlierPlaces', '$earlierRunValues')
        foreach ($statement in $tree.EndBlock.Statements) {
            if ($statement -is [System.Management.Automation.Language.AssignmentStatementAst] -and $names -contains $statement.Left.Extent.Text) { . ([scriptblock]::Create($statement.Extent.Text)) }
            if ($statement -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $statement.Name -eq 'Remove-OldOpenWith') { . ([scriptblock]::Create($statement.Extent.Text)) }
        }
        function Remove-OpenWithValues([string]$progId, [string[]]$extensions) { Write-Output "open=$progId $($extensions -join ' ')" }
        $earlierPlaces | ForEach-Object { Write-Output "place=$_" }
        $earlierRunValues | ForEach-Object { Write-Output "run=$_" }
        Remove-OldOpenWith
        """;

    /// <summary>
    /// The package written from a listing holds one alias per app, by its name, and none under a name an app had before
    /// (axClaude.exe, axDescribe.exe, axStart.exe and the rest are gone).
    /// </summary>
    [Fact]
    public void The_manifest_holds_the_apps_aliases_and_no_former_name()
    {
        var listing = JsonNode.Parse(Dispatch.ListingJson())!.AsArray();

        using var temp = new TempFolder("axkit-manifest");
        var apps = temp.File("apps.json", listing.ToJsonString());
        var manifest = Path.Combine(temp.Path, "AppxManifest.xml");
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", Path.Combine(SourceTexts.RepositoryRoot(), "tools", "make-manifest.ps1"), "-Apps", apps, "-Out", manifest, "-Version", "1.2.3" })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "make-manifest.ps1 did not end");
        Assert.True(result.ExitCode == 0, result.Error + result.Printed);

        var text = File.ReadAllText(manifest);
        foreach (var app in Dispatch.Apps)
        {
            Assert.Contains($"<uap5:ExecutionAlias Alias=\"{app.Name}.exe\" />", text, StringComparison.Ordinal);
        }

        foreach (var former in new[] { "axClaude", "axDescribe", "axStart", "axTask", "axAutomate", "axClip", "axPreview" })
        {
            Assert.DoesNotContain($"\"{former}.exe\"", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// What update.log holds of a line (bundle SPEC AX-5.1a): install.ps1's Get-LoggedText, its two functions read off
    /// the script and run by Windows PowerShell under a planted profile whose folder has two words, writes axKit's
    /// program folder by that name and every other path as its kind and its name's length, the account's folder never.
    /// </summary>
    [Fact]
    public void The_update_log_names_no_path_of_the_account()
    {
        var profile = @"C:\" + @"Users\First Last";
        var programs = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        using var temp = new TempFolder("axkit-install-log");
        var lines = temp.File("lines.txt", string.Join("\n",
            $@"Installing into {profile}\AppData\Local\Programs\AxKit.",
            $@"Copied {profile}\Desktop\plan.md, done",
            $"Started \"{programs}\\nodejs\\node.exe\" in {profile}\\work",
            "Could not write \"\\\\?\\C:\\temp\\it's.txt\": denied",
            @"Could not find file 'C:\work\John's notes\plan.md'."));
        var output = Path.Combine(temp.Path, "logged.txt");
        var probe = temp.File("probe.ps1", """
            param([string]$Script, [string]$Lines, [string]$Out)
            $tree = [System.Management.Automation.Language.Parser]::ParseFile($Script, [ref]$null, [ref]$null)
            $found = $tree.FindAll({ param($a) $a -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $a.Name -in @('Get-PathWords', 'Get-LoggedText') }, $true)
            foreach ($one in $found) { . ([scriptblock]::Create($one.Extent.Text)) }
            Get-Content -LiteralPath $Lines | ForEach-Object { Get-LoggedText $_ } | Set-Content -LiteralPath $Out -Encoding UTF8
            """);
        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", probe, "-Script", Path.Combine(SourceTexts.RepositoryRoot(), "install.ps1"), "-Lines", lines, "-Out", output })
        {
            start.ArgumentList.Add(argument);
        }

        start.Environment["USERPROFILE"] = profile;
        start.Environment["LOCALAPPDATA"] = profile + @"\AppData\Local";
        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the probe of install.ps1 did not end");
        Assert.True(result.ExitCode == 0, result.Error + result.Printed);

        Assert.Equal(
            [
                "Installing into axKit's program folder.",
                "Copied a .md file, its name 7 characters, done",
                "Started \"a .exe file, its name 8 characters\" in a file, its name 4 characters",
                "Could not write \"a .txt file, its name 8 characters\": denied",
                "Could not find file 'a .md file, its name 7 characters'.",
            ],
            File.ReadAllLines(output));
    }
    /// <summary>The licence and the notices every kind of distribution carries beside AxKit.exe (store-distribution.md 3.1).</summary>
    private static readonly string[] Notices = ["LICENSE", "NOTICE.md", "PRIVACY.md", "THIRD-PARTY-NOTICES.md"];

    /// <summary>
    /// The zip, the installed folder and the Store package carry the same four files: publish.ps1 keeps them in one list,
    /// <c>$notices</c>, which both its zip and its package copy into their folder (the package before makeappx packs
    /// it), and install.ps1 copies each into the installed folder. The package once carried none of them.
    /// </summary>
    [Fact]
    public void Every_kind_of_distribution_carries_the_licence_and_the_notices()
    {
        var root = SourceTexts.RepositoryRoot();
        foreach (var name in Notices)
        {
            Assert.True(File.Exists(Path.Combine(root, name)), name + " is not at the repository's root");
        }

        var publish = File.ReadAllText(Path.Combine(root, "publish.ps1"));
        var listAt = publish.IndexOf("$notices = @(", StringComparison.Ordinal);
        Assert.True(listAt > 0, "publish.ps1 has no $notices list");
        var list = publish[(listAt + "$notices = @(".Length)..publish.IndexOf(')', listAt)];
        Assert.Equal(Notices, list.Split(',').Select(name => name.Trim().Trim('\'')).ToArray());

        // The package: copied into the package folder before makeappx packs it.
        var msix = publish[publish.IndexOf("if ($Msix) {", StringComparison.Ordinal)..publish.IndexOf("& $makeappx pack", StringComparison.Ordinal)];
        Assert.Contains("Copy-Notices $package", msix, StringComparison.Ordinal);

        // The zip: copied into its folder before it is zipped.
        var zip = publish[publish.IndexOf("if ($ZipOnly) {", StringComparison.Ordinal)..publish.IndexOf("Compress-Archive", StringComparison.Ordinal)];
        Assert.Contains("Copy-Notices $out", zip, StringComparison.Ordinal);

        // The installed folder: among the files install.ps1 copies.
        var install = File.ReadAllText(Path.Combine(root, "install.ps1"));
        var filesAt = install.IndexOf("$files = @(", StringComparison.Ordinal);
        Assert.True(filesAt > 0, "install.ps1 has no $files list");
        var files = install[filesAt..install.IndexOf('\n', filesAt)];
        foreach (var name in Notices)
        {
            Assert.Contains("'" + name + "'", files, StringComparison.Ordinal);
        }

        Assert.DoesNotContain(publish, c => c > 127);
    }

    /// <summary>
    /// The uninstall's removal of the settings (AX-2.1a) is held to its fixed list in install.ps1 itself: -RemoveSettings
    /// alone is refused before anything is installed or removed, the list is built from Windows' own roots before
    /// anything is removed, Remove-DataFolder is called with that list and nothing else, and it is the script's one
    /// recursive removal through .NET.
    /// </summary>
    [Fact]
    public void The_uninstall_removes_settings_only_by_its_fixed_list()
    {
        var script = File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), "install.ps1"));
        var refusal = script.IndexOf("if ($RemoveSettings -and -not $Uninstall) {", StringComparison.Ordinal);
        Assert.True(refusal > 0, "install.ps1 does not refuse -RemoveSettings without -Uninstall");
        Assert.True(refusal < script.IndexOf("Say \"Installing axKit", StringComparison.Ordinal), "the refusal comes after the install has begun");

        // An error during an uninstall says the uninstall failed, not an install.
        Assert.Contains("$what = if ($Uninstall) { 'removed' } else { 'installed' }", script, StringComparison.Ordinal);

        var uninstall = script[script.IndexOf("# Windows' own folders, asked as AppPaths asks them", StringComparison.Ordinal)..];
        Assert.Contains("$roamingRoot = [Environment]::GetFolderPath('ApplicationData', 'DoNotVerify')", uninstall, StringComparison.Ordinal);
        Assert.Contains("$localRoot = [Environment]::GetFolderPath('LocalApplicationData', 'DoNotVerify')", uninstall, StringComparison.Ordinal);
        var named = uninstall.IndexOf("$dataFolders = @([IO.Path]::Combine($roamingRoot, 'AxKit'), [IO.Path]::Combine($localRoot, 'AxKit'))", StringComparison.Ordinal);
        var list = uninstall.IndexOf("try { $dataFolders = @(Get-DataFolders $roamingRoot $localRoot $userFolder) }", StringComparison.Ordinal);
        Assert.True(named > 0 && list > named, "the uninstall does not check its list of the settings folders after naming them");
        Assert.Equal("if ($RemoveSettings) {", uninstall[named..list].Split('\n')[1].Trim());
        Assert.True(list < uninstall.IndexOf("Stop-Background", StringComparison.Ordinal), "the list is checked after something was stopped");

        // With -RemoveSettings no copy of axKit may run from anywhere, checked before the installation is removed.
        var anyCopy = uninstall.IndexOf("$running = @(Get-Process -Name (@('AxKit')", StringComparison.Ordinal);
        Assert.True(anyCopy > 0 && anyCopy < uninstall.IndexOf("Remove-Installation", StringComparison.Ordinal), "the removal of the settings does not wait for every copy of axKit to be closed");

        // Remove-DataFolder: one call, with the list.
        Assert.Equal(1, CountOf(script, "Remove-DataFolder $"));
        Assert.Contains("Remove-DataFolder $_ $dataFolders", uninstall, StringComparison.Ordinal);
        // Its one recursive removal, and the removal of a link inside as a link alone.
        Assert.Equal(1, CountOf(script, "[IO.Directory]::Delete($folder, $true)"));
        Assert.Equal(1, CountOf(script, "[IO.Directory]::Delete($entry, $false)"));
        Assert.Equal(2, CountOf(script, "[IO.Directory]::Delete("));
    }

    /// <summary>
    /// The functions of the uninstall's removal, taken out of install.ps1 by PowerShell's own parser and run alone on a
    /// temporary folder that stands for the user's: the two AxKit folders under the AppData roots go; Documents\axKit, a
    /// folder beside them, a folder inside one of them given alone and a link in their place are refused and stay; a
    /// root that is not a full path, a drive's root and a folder that is or holds Documents\axKit build no list; and
    /// the sentence names what was left and where.
    /// </summary>
    [Fact]
    public void The_removal_of_the_settings_takes_the_two_folders_and_never_Documents()
    {
        using var temp = new TempFolder("axkit-uninstall");
        var roaming = Path.Combine(temp.Path, "AppData", "Roaming");
        var local = Path.Combine(temp.Path, "AppData", "Local");
        var user = Path.Combine(temp.Path, "Documents", "axKit");
        var settings = temp.File(Path.Combine("AppData", "Roaming", "AxKit", "axDown.json"), "{}");
        var log = temp.File(Path.Combine("AppData", "Local", "AxKit", "logs", "axDown.log"), "a line");
        var made = temp.File(Path.Combine("Documents", "axKit", "Templates", "a template.json"), "{}");
        var beside = temp.File(Path.Combine("AppData", "Roaming", "Other", "keep.txt"), "kept");
        var runner = temp.File("runner.ps1", RemovalRunner);

        var start = new ProcessStartInfo(SystemPrograms.PowerShell);
        foreach (var argument in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", runner, "-Install", Path.Combine(SourceTexts.RepositoryRoot(), "install.ps1"), "-Root", temp.Path })
        {
            start.ArgumentList.Add(argument);
        }

        var result = ProcessRun.Run(start, [], ScriptLimit.ForOneStart);
        Assert.False(result.TimedOut, "the removal's runner did not end");
        Assert.True(result.ExitCode == 0, result.Error + result.Printed);
        var lines = result.Printed.Split('\n').Select(line => line.TrimEnd('\r')).Where(line => line.Contains('=')).ToDictionary(line => line[..line.IndexOf('=')], line => line[(line.IndexOf('=') + 1)..]);

        var roamingAxKit = Path.Combine(roaming, "AxKit");
        var localAxKit = Path.Combine(local, "AxKit");
        Assert.Equal(roamingAxKit + "|" + localAxKit, lines["folders"]);
        Assert.Equal("False", lines["other"]);
        Assert.Equal("False", lines["documents"]);
        Assert.Equal("False", lines["inside"]);
        Assert.Equal("False", lines["link"]);
        Assert.Equal("True", lines["linked-kept"]);
        Assert.Equal("2", lines["removed"]);
        Assert.Equal("True", lines["inner-kept"]);
        Assert.Equal("refused", lines["documents-link"]);
        Assert.Equal("refused", lines["empty-root"]);
        Assert.Equal("refused", lines["relative-root"]);
        Assert.Equal("refused", lines["drive-root"]);
        Assert.Equal("refused", lines["parent-root"]);
        Assert.Equal("refused", lines["is-documents"]);
        Assert.Equal("refused", lines["inside-documents"]);
        Assert.Equal("refused", lines["holds-documents"]);
        Assert.Equal($"axKit was removed; it left your settings and logs in {roamingAxKit} and {localAxKit}, and what you made in {user}.", lines["left"]);
        Assert.Equal($"axKit was removed, with {roamingAxKit} and {localAxKit}; it left what you made in {user}.", lines["with"]);

        Assert.False(File.Exists(settings));
        Assert.False(File.Exists(log));
        Assert.False(Directory.Exists(roamingAxKit));
        Assert.False(Directory.Exists(localAxKit));
        Assert.True(File.Exists(made), "Documents\\axKit lost a file");
        Assert.True(File.Exists(beside), "a folder beside axKit's lost a file");
    }

    /// <summary>
    /// The runner of the removal's test, in Windows PowerShell as install.ps1 runs: it defines Say and the three functions
    /// of the removal from install.ps1's parsed text, and nothing else of it runs.
    /// </summary>
    private const string RemovalRunner = """
        param([string]$Install, [string]$Root)
        $ErrorActionPreference = 'Stop'
        $tokens = $null
        $errors = $null
        $ast = [System.Management.Automation.Language.Parser]::ParseFile($Install, [ref]$tokens, [ref]$errors)
        $names = @('Say', 'Get-DataFolders', 'Remove-DataFolder', 'Get-UninstallSentence')
        $found = $ast.FindAll({ param($node) $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $names -contains $node.Name }, $false)
        if (@($found).Count -ne $names.Count) { throw "install.ps1 does not define every one of $($names -join ', ')" }
        foreach ($function in $found) { . ([scriptblock]::Create($function.Extent.Text)) }

        $roaming = Join-Path $Root 'AppData\Roaming'
        $local = Join-Path $Root 'AppData\Local'
        $user = Join-Path $Root 'Documents\axKit'
        $folders = @(Get-DataFolders $roaming $local $user)
        Write-Output ('folders=' + ($folders -join '|'))
        Write-Output ('left=' + (Get-UninstallSentence $folders @() $user))
        Write-Output ('other=' + (Remove-DataFolder (Join-Path $roaming 'Other') $folders))
        Write-Output ('documents=' + (Remove-DataFolder $user $folders))
        Write-Output ('inside=' + (Remove-DataFolder (Join-Path $roaming 'AxKit\nothing') $folders))

        # A link in the place of the roaming folder, to Documents\axKit: refused, and what it leads to stays.
        $linkedRoaming = Join-Path $Root 'Linked\Roaming'
        New-Item -ItemType Directory -Force $linkedRoaming | Out-Null
        $link = Join-Path $linkedRoaming 'AxKit'
        New-Item -ItemType Junction -Path $link -Value $user | Out-Null
        $linked = @(Get-DataFolders $linkedRoaming $local (Join-Path $Root 'Elsewhere\axKit'))
        Write-Output ('link=' + (Remove-DataFolder $link $linked))
        Write-Output ('linked-kept=' + (Test-Path -LiteralPath (Join-Path $user 'Templates\a template.json')))
        [IO.Directory]::Delete($link, $false)

        # A link inside the roaming folder, to Documents\axKit: the folder goes, the link with it, and what it leads
        # to stays (.NET Framework's removal under Windows PowerShell 5.1 does not follow a link inside).
        New-Item -ItemType Junction -Path (Join-Path $roaming 'AxKit\inner') -Value $user | Out-Null
        Write-Output ('removed=' + @($folders | Where-Object { Remove-DataFolder $_ $folders }).Count)
        Write-Output ('inner-kept=' + (Test-Path -LiteralPath (Join-Path $user 'Templates\a template.json')))
        Write-Output ('with=' + (Get-UninstallSentence @() $folders $user))

        # Documents\axKit as a link to another folder: that folder is held as Documents\axKit is.
        $real = Join-Path $Root 'Real\AxKit'
        New-Item -ItemType Directory -Force $real | Out-Null
        $linkedUser = Join-Path $Root 'LinkedDocuments\axKit'
        New-Item -ItemType Directory -Force (Split-Path -Parent $linkedUser) | Out-Null
        New-Item -ItemType Junction -Path $linkedUser -Value $real | Out-Null
        $answer = try { $null = Get-DataFolders (Join-Path $Root 'Real') $local $linkedUser; 'built' } catch { 'refused' }
        Write-Output ('documents-link=' + $answer)
        [IO.Directory]::Delete($linkedUser, $false)

        foreach ($case in @(
            @('empty-root', '', $local, $user),
            @('relative-root', 'AppData\Roaming', $local, $user),
            @('drive-root', [IO.Path]::GetPathRoot($Root), $local, $user),
            @('parent-root', (Join-Path $Root 'AppData\..\Roaming'), $local, $user),
            @('is-documents', (Join-Path $Root 'Documents'), $local, (Join-Path $Root 'Documents\AxKit')),
            @('inside-documents', (Join-Path $Root 'Documents\axKit\Roaming'), $local, $user),
            @('holds-documents', $roaming, $local, (Join-Path $roaming 'AxKit\Documents\axKit')))) {
            $answer = try { $null = Get-DataFolders $case[1] $case[2] $case[3]; 'built' } catch { 'refused' }
            Write-Output ($case[0] + '=' + $answer)
        }
        """;

    private static int CountOf(string text, string part)
    {
        var count = 0;
        for (var at = text.IndexOf(part, StringComparison.Ordinal); at >= 0; at = text.IndexOf(part, at + part.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
