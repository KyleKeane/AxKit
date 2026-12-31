<#
.SYNOPSIS
  Adds a new app to the bundle: its folders, a first window, its documents and every registration place a script can
  write (docs/axKit/app-kit.md AK-1.2, docs/axKit/adding-an-app.md), and prints the places left to write by hand.

.DESCRIPTION
  Run it from a clean working tree on a branch of its own; review the result with git diff, then build and run the tests
  (test.ps1). It writes:
    - src\<Project> (the window: <Project>.csproj, <Project>App.cs, <Project>Keys.cs, <Short>Form.cs on the
      bundle's navigator ItemForm, every app being on a window type, HelpText.cs, CLAUDE.md), src\<Project>.Core
      (<Short>Settings.cs, <Short>Lines.cs, CLAUDE.md) and tests\<Project>.Tests, and the window's line in
      docs\axKit\components.json; tools\check-new-app.ps1 makes an app with it in a clean copy and builds and tests it;
    - docs\<Name>\SPEC.md, user-guide.md and nvda-test-plan.md as stubs, and
      tests\scripts\<Name>\01-start.txt for tools\AxAutomate;
    - the app's line in Dispatch.Apps (its window's type, the navigator, and its Data as a draft, which is the
      author's to decide) with its verb constant and its usage line (src\AxKit.Core\Dispatch.cs), its line
      in Program.cs's table, its guide's line in AxKit.Core.csproj (ai-help.md AH-7.2), the KeyTests and
      ListMoveKeysTests entries, the app order DispatchTests expects, the solution's three projects with their rows of
      the Test build, the test projects' lock files (dotnet restore AxKit.sln with force-evaluate, which changes no
      package), the icon (tools\make-icon.ps1), AxKit.csproj's description, the taskbar id in docs\axKit\SPEC.md
      AX-1.6;
    - drafts, to be rewritten in real words, of the app's line in README.md, docs\axKit\README.md, docs\axKit\SPEC.md
      section 3, docs\axKit\apps.md (written again by tools\apps-page.ps1) and CHANGELOG.md.
  What reads Dispatch.Apps needs nothing: the installer (AxKit.exe apps), run.ps1, make-icon.ps1, the project
  references (a glob), the Window menu and the other lists of the windows.

.EXAMPLE
  .\tools\new-app.ps1 axSample sample Tools Files -Description 'axSample, an example of a new app'
  .\tools\new-app.ps1 axOCR ocr Documents Files -Description 'axOCR, the text of a picture' -IconLetters Ao -IconRgb 60,90,40

.ROLE
  Group: make
  For: coordinator
  Example: .\tools\new-app.ps1 axSample sample Tools Files -Description 'axSample, an example of a new app'
#>
[CmdletBinding()]
param(
    # The app's name as shown and spoken, "ax" and a capital: axSample.
    [Parameter(Mandatory = $true, Position = 0)] [string]$Name,
    # What AxKit.exe takes: sample.
    [Parameter(Mandatory = $true, Position = 1)] [string]$Verb,
    # Its group in the Window menu and its block of four function keys (AX-9.2, AX-8.18 rule 6): GettingAround, Documents,
    # Tools (apps); Programs, Ai or Utilities for an access layer, an app that works through a
    # program axKit does not include (AX-11.1; its line in Dispatch.Apps then needs AccessLayerFor, which a test asks for).
    [Parameter(Mandatory = $true, Position = 2)] [ValidateSet('GettingAround', 'Documents', 'Tools', 'Programs', 'Ai', 'Utilities')] [string]$Group,
    # What it opens from a path: Nothing, Folders, Files or FilesAndFolders.
    [Parameter(Mandatory = $true, Position = 3)] [ValidateSet('Nothing', 'Folders', 'Files', 'FilesAndFolders')] [string]$Opens,
    # The Start menu's description: the name, a comma, what the app is.
    [string]$Description,
    # For an app of the group AccessLayers: the program it works through, "Claude Code"; its title is then
    # "<name>, access layer for <program>" in every list (AX-11.1), its description starts with that title and a colon,
    # and its Dispatch.Apps line carries AccessLayerFor, which DispatchTests asks for.
    [string]$AccessLayerFor,
    # The name of its code (folders, classes, icon): "Ax" and the rest of the name unless given.
    [string]$Project,
    # The letters of its requirements in its SPEC.md, AC for axCalc: the first two letters after "ax" unless given.
    [string]$Prefix,
    # The icon's two letters and its colour; a pair no other app has unless given.
    [string]$IconLetters,
    [int[]]$IconRgb = @(80, 80, 120)
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path (Split-Path -Parent $MyInvocation.MyCommand.Path) '..')).ProviderPath
. (Join-Path $root 'tools\apps.ps1')
$existing = @(Get-AxKitApps $root)

# ---- the names ----
if ($Name -cnotmatch '^ax[A-Z][A-Za-z0-9]*$') { throw "The name is 'ax' and a capital, as axSample: $Name" }
if ($Verb -cnotmatch '^[a-z][a-z0-9]*$') { throw "The verb is lower-case letters and digits, as sample: $Verb" }
if (-not $Project) { $Project = 'Ax' + $Name.Substring(2) }
if ($Project -cnotmatch '^Ax[A-Z][A-Za-z0-9]*$' -or $Project -like 'AxKit*') { throw "The project name is 'Ax' and a capital, not AxKit: $Project" }
$short = $Project.Substring(2)
$constant = $Project
if (-not $Prefix) { $Prefix = $short.Substring(0, [Math]::Min(2, $short.Length)).ToUpperInvariant() }
$what = if ($Description) { $Description } else { "$Name, a new app of the bundle" }
if (-not $what.StartsWith("$Name, ")) { throw "The description starts with the name and a comma: '$Name, what it is'" }
$what = $what.Substring($Name.Length + 2)
$Description = "$Name, $what"
if (($Group -in 'Programs', 'Ai', 'Utilities') -ne [bool]$AccessLayerFor) { throw "An access layer (the groups Programs, Ai and Utilities) names its program with -AccessLayerFor, and no other app does." }
$title = if ($AccessLayerFor) { "$Name, access layer for $AccessLayerFor" } else { $Name }
if ($AccessLayerFor) { $Description = "${title}: $what" }

foreach ($app in $existing) {
    if ($app.Name -eq $Name -or $app.Verb -eq $Verb -or $app.Project -eq $Project) { throw "$($app.Name) already has that name, verb or project ($($app.Verb), $($app.Project))." }
}
if ($Verb -in 'axkit', 'mcp', 'apps') { throw "$Verb is the bundle's own verb." }
foreach ($folder in "src\$Project", "src\$Project.Core", "tests\$Project.Tests", "docs\$Name") {
    if (Test-Path (Join-Path $root $folder)) { throw "$folder already exists." }
}

if (-not $IconLetters) {
    $taken = @($existing | ForEach-Object { $_.Icon.Letters })
    foreach ($letter in ($short.ToLowerInvariant().ToCharArray() + [char[]]'bcdefghijklmnopqrstuvwxyz')) {
        if ($taken -notcontains ('A' + $letter)) { $IconLetters = 'A' + $letter; break }
    }
}
if (@($existing | Where-Object { $_.Icon.Letters -ceq $IconLetters }).Count -gt 0) { throw "Another app's icon has the letters $IconLetters." }
if ($IconRgb.Count -ne 3) { throw '-IconRgb is three numbers: red, green, blue.' }

$opensWhat = switch ($Opens) { 'Folders' { 'folder' } 'Files' { 'file' } 'FilesAndFolders' { 'folder or file' } default { '' } }
$argumentText = if ($opensWhat) { "[<$opensWhat>]" } else { '' }
# The words of the entry's Data until its author writes them: a few words with no full stop (PrivateWindowsTests).
$dataDraft = 'a draft, not decided yet: say what the window holds and choose its class'
$today = Get-Date -Format 'yyyy-MM-dd'

# ---- writing ----
$utf8 = New-Object System.Text.UTF8Encoding($false)
$written = New-Object System.Collections.Generic.List[string]

function Expand([string]$template) {
    $text = $template.Replace('{{Name}}', $Name).Replace('{{Project}}', $Project).Replace('{{Short}}', $short).Replace('{{Name}}', $Name)
    $text = $text.Replace('{{Verb}}', $Verb).Replace('{{P}}', $Prefix).Replace('{{What}}', $what).Replace('{{Date}}', $today)
    # The long dash of the spec's title, written here by its code so that the script stays ASCII (tools/script-lint.ps1).
    return $text.Replace('{{Args}}', $argumentText).Replace('{{OpensWhat}}', $opensWhat).Replace('{{Constant}}', $constant).Replace('{{Dash}}', [string][char]0x2014)
}

function New-TextFile([string]$relative, [string]$template) {
    $path = Join-Path $root $relative
    New-Item -ItemType Directory -Force (Split-Path -Parent $path) | Out-Null
    $text = (Expand $template) -replace "`r?`n", "`r`n"
    [System.IO.File]::WriteAllText($path, $text.TrimEnd() + "`r`n", $utf8)
    $written.Add($relative)
}

# An existing file changed by a function of its text, its line ending and its byte order mark kept; the change must
# change something.
function Edit-TextFile([string]$relative, [scriptblock]$change) {
    $path = Join-Path $root $relative
    $bytes = [System.IO.File]::ReadAllBytes($path)
    $bom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $text = [System.IO.File]::ReadAllText($path)
    $nl = if ($text.Contains("`r`n")) { "`r`n" } else { "`n" }
    $new = & $change $text $nl
    if ($new -eq $text) { throw "Nothing changed in ${relative}: the place to write was not found." }
    [System.IO.File]::WriteAllText($path, $new, (New-Object System.Text.UTF8Encoding($bom)))
    $written.Add($relative)
}

# The text with $line inserted after the last line that matches $pattern.
function Add-AfterLast([string]$text, [string]$nl, [string]$pattern, [string]$line) {
    $found = [regex]::Matches($text, "(?m)$pattern(\r?)$")
    if ($found.Count -eq 0) { return $text }
    $last = $found[$found.Count - 1]
    $at = $last.Index + $last.Length
    # The new line goes before the line's own ending, which the match may have taken.
    if ($at -gt 0 -and $text[$at - 1] -eq "`r") { $at-- }
    return $text.Insert($at, $nl + $line)
}

# ---- the window, src\<Project> ----
New-TextFile "src\$Project\$Project.csproj" @'
<Project Sdk="Microsoft.NET.Sdk">

  <!-- {{Name}}'s window side, as a class library inside AxKit.exe (docs/axKit/SPEC.md AX-1.7): the window, its key table
       and its texts; the pure code is {{Project}}.Core. -->
  <PropertyGroup>
    <TargetFramework>$(AxKitDotNet)-windows</TargetFramework>
    <UseWindowsForms>true</UseWindowsForms>
    <RootNamespace>{{Project}}</RootNamespace>
    <AssemblyName>{{Name}}</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\{{Project}}.Core\{{Project}}.Core.csproj" />
    <ProjectReference Include="..\AxKit.Core\AxKit.Core.csproj" />
    <ProjectReference Include="..\AxKit.Forms\AxKit.Forms.csproj" />
  </ItemGroup>

  <ItemGroup>
    <!-- Help, User guide shows this file. -->
    <EmbeddedResource Include="..\..\docs\{{Name}}\user-guide.md" LogicalName="UserGuide.md" />
  </ItemGroup>

</Project>
'@

if ($Opens -eq 'Nothing') {
    New-TextFile "src\$Project\${Project}App.cs" @'
using {{Project}}.Core;
using AxKit.Core;
using AxKit.Forms;

namespace {{Project}};

/// <summary>
/// {{Name}}'s entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe {{Verb}}</c> calls <see cref="Run"/>, one
/// call into the bundle's <see cref="AppHost"/> with the settings and <see cref="{{Short}}Form"/>. It takes no path;
/// any argument is reported with the usage text.
/// </summary>
public static class {{Project}}App
{
    public static readonly string Name = Dispatch.Of(Dispatch.{{Constant}}).Name;

    public const string Usage = """
        Usage: AxKit {{Verb}}
               {{Name}}            the same, as the installed console command

          --help, --version  this text, or the version
        """;

    public static void Run(string[] args) =>
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            if (arguments.Length > 0)
            {
                AppHost.BadCommandLine(Name, $"{{Name}} takes no arguments: {string.Join(" ", arguments)}", Usage);
                return null;
            }

            var settings = {{Short}}Settings.Load({{Short}}Settings.DefaultPath, out var settingsError);
            return new {{Short}}Form(null, settings, settingsError);
        });
}
'@
} else {
    New-TextFile "src\$Project\${Project}App.cs" @'
using {{Project}}.Core;
using AxKit.Core;
using AxKit.Forms;

namespace {{Project}};

/// <summary>
/// {{Name}}'s entry point inside axKit (docs/axKit/SPEC.md AX-1.7): <c>AxKit.exe {{Verb}} [&lt;{{OpensWhat}}&gt;]</c> calls
/// <see cref="Run"/>, one call into the bundle's <see cref="AppHost"/> with the one path of the command line, the
/// settings and <see cref="{{Short}}Form"/>.
/// </summary>
public static class {{Project}}App
{
    public static readonly string Name = Dispatch.Of(Dispatch.{{Constant}}).Name;

    public const string Usage = """
        Usage: AxKit {{Verb}} {{Args}}
               {{Name}} {{Args}}  the same, as the installed console command

          <{{OpensWhat}}>  what {{Name}} opens; without one, nothing
          --help, --version  this text, or the version
        """;

    public static void Run(string[] args) =>
        AppHost.Run(Name, Name, Usage, args, arguments =>
        {
            if (!AppHost.OnePath(Name, "{{OpensWhat}}", Usage, arguments, out var path))
            {
                return null;
            }

            var settings = {{Short}}Settings.Load({{Short}}Settings.DefaultPath, out var settingsError);
            return new {{Short}}Form(path, settings, settingsError);
        });
}
'@
}

New-TextFile "src\$Project\${Project}Keys.cs" @'
using AxKit.Forms;

namespace {{Project}};

/// <summary>
/// {{Name}}'s window-specific keys (SPEC.md {{P}}-7; bundle AX-8): the navigator's shared keys (<see cref="ItemKeys"/>,
/// the moves of every list among them, AX-8.18) and none of its own yet. A key is changed here and nowhere else: the
/// menu items, the commands of <c>{{Short}}Form</c> and the F1 text read this table. The bundle-wide keys (F1, the
/// palette, the control keys, find, Ctrl+S, text size) are <c>AxKit.Forms.BundleKeys</c>.
/// </summary>
public static class {{Project}}Keys
{
    /// <summary>Every key of the window with its name, for the collision test and the F1 text.</summary>
    public static readonly IReadOnlyList<(string Name, Keys Key)> All = [.. ItemKeys.All];
}
'@

New-TextFile "src\$Project\${short}Form.cs" @'
using {{Project}}.Core;
using AxKit.Core;
using AxKit.Forms;

namespace {{Project}};

/// <summary>
/// {{Name}}'s window (SPEC.md {{P}}-2): the bundle's navigator, <see cref="ItemForm"/> (docs/axKit/framework.md, every
/// app on a window type), which holds the list, the detail pane, the moves, the shared keys, the notices, the fonts,
/// the window's place and the update flow. One level of lines; nothing changes yet, and each change is refused in one
/// sentence. A first draft from tools/new-app.ps1; axWorkflow's <c>AutomateForm</c> is an example of a window grown
/// from here.
/// </summary>
public sealed class {{Short}}Form : ItemForm
{
    private const string ViewOnly = "{{Name}} only shows its lines so far";

    private readonly MenuStrip _menu = new();
    private readonly ToolStripMenuItem _sessionMenu = new("&Session");
    private readonly ToolStripMenuItem _actionsMenu = new();
    private readonly string? _path;
    private readonly IReadOnlyList<string> _lines;

    public {{Short}}Form(string? path, {{Short}}Settings settings, string? settingsError)
        : base({{Project}}App.Name, settings, {{Short}}Settings.DefaultPath, settingsError)
    {
        _path = path;
        _lines = {{Short}}Lines.For(path);

        // ---- menus and keys ({{P}}-7): one command list (docs/axKit/app-kit.md AK-2), each key from the tables ----
        _sessionMenu.DropDownItems.Add(CreateExitItem());

        // Context (AX-9.11): what acts on the line the focus is on.
        var lineMenu = new ToolStripMenuItem("&Line");
        lineMenu.DropDownItems.Add(Item("&Read in full", ReadAll, ItemKeys.ReadAll, CommandMark.Read));

        // Options, as the other windows' (AX-6): the window's own submenus and items first, then Text, General, Developer.
        var options = new ToolStripMenuItem("&Options");
        options.DropDownItems.Add(CreateTextMenu());
        options.DropDownItems.Add(CreateGeneralMenu());
        options.DropDownItems.Add(CreateDeveloperMenu());

        var help = CreateHelpMenu(HelpText.UserGuide, "{{Name}} &resources",
            [("&Adding an app to axKit", "https://github.com/KyleKeane/AxKit/blob/main/docs/axKit/adding-an-app.md")]);

        // The bundle's eight menus (AX-9.1), Window, axKit and Help ending the bar in every window.
        PlaceMenuBar(_menu, _sessionMenu, _actionsMenu, new ToolStripMenuItem(), CreateContextMenu(lineMenu, lineMenu, lineMenu), options, help);
        PlaceControls(_menu);
        Fill(select: null);
    }

    // ---- what the window base asks for ----

    protected override string Shortcuts => HelpText.Shortcuts;

    protected override IReadOnlyList<string> RestartArguments() => _path is null ? [Dispatch.{{Constant}}] : [Dispatch.{{Constant}}, _path];

    // ---- the one level ({{P}}-2.1) ----

    // The title is the window base's (bundle AX-9.6): what is open, the app's name, the path; the name alone with nothing open.
    protected override (IReadOnlyList<ItemRow> Rows, string Name, Opened? Title, string Place) ReadLevel()
    {
        var rows = _lines.Select((line, i) => new ItemRow(false, "line:" + i, line, line)).ToList();
        var name = {{Short}}Lines.Name(_path);
        return (rows, $"{name}, {rows.Count} lines", {{Short}}Lines.Title(_path), _path ?? string.Empty);
    }

    protected override ItemDetail DetailOf(ItemRow? row) =>
        new("Details", row?.Key, null, [new ItemDetailLine(row?.Label ?? "Nothing selected")]);

    // ---- what this draft refuses ----

    protected override string? RenameRefused(ItemRow row) => ViewOnly;

    protected override void DeleteRow(ItemRow row) => Announce(ViewOnly, true);

    protected override void NewItem() => Announce(ViewOnly, true);

    protected override void NewList() => Announce(ViewOnly, true);

    protected override void Undo() => Announce("Nothing to undo: nothing changes here", true);
}
'@

New-TextFile "src\$Project\HelpText.cs" @'
using System.Reflection;
using AxKit.Core;
using AxKit.Forms;

namespace {{Project}};

/// <summary>The texts {{Name}} shows as notices: the keyboard shortcuts (F1) and the user guide; About is the bundle's (<c>AxKit.Core.BundleAbout</c>).</summary>
public static class HelpText
{
    /// <summary>The F1 text (SPEC.md {{P}}-7): a first line naming the text's own keys, then one Markdown heading per group (bundle AX-7.2): the bundle-wide keys, then {{Name}}'s own, then the bundle's Notices section. The first line, the bundle's section and the Notices section come from <c>BundleHelp</c>.</summary>
    public static readonly string Shortcuts = BundleHelp.Section(
        {{Project}}App.Name,
        [
            $"{BundleKeys.Text(BundleKeys.Find)}: find a line in the list. {BundleKeys.Text(BundleKeys.FindNext)} and {BundleKeys.Text(BundleKeys.FindPrevious)}: next or previous match",
        ]) + """
        ## {{Name}}
          Up and Down: the lines of the list
        """ + BundleHelp.NoticesSection({{Project}}App.Name, "the list");

    /// <summary>docs/{{Name}}/user-guide.md, embedded by {{Project}}.csproj.</summary>
    public static string UserGuide() => EmbeddedText.Read(Assembly.GetExecutingAssembly(), "UserGuide.md", "docs/{{Name}}/user-guide.md");
}
'@

New-TextFile "src\$Project\CLAUDE.md" @'
# {{Name}}, the window

The WinForms side of {{Name}}: one level of lines on the bundle's navigator, `AxKit.Forms/ItemForm`. The pure code is `src/{{Project}}.Core`, with its own `CLAUDE.md`. The spec is `docs/{{Name}}/SPEC.md` ("SPEC.md" below); the guide `docs/{{Name}}/user-guide.md` is embedded by `{{Project}}.csproj` for Help, User guide; the manual test plan is `docs/{{Name}}/nvda-test-plan.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\run.ps1 -App {{Verb}}               # build axKit and start {{Name}}
.\test.ps1 {{Project}}                 # the tests in Release, as CI runs them
```

## Where things are

- `{{Project}}App`: the entry point `Run` that axKit's `Program` calls (bundle AX-1.7), one call into `AxKit.Forms/AppHost.Run`.
- `{{Short}}Form`: the window (SPEC.md {{P}}-2) on the bundle's navigator (`AxKit.Forms/ItemForm`, docs/axKit/framework.md; `.\tools\components.ps1 -Members navigator` says what it gives); its commands are menu items and keys of one command list (docs/axKit/app-kit.md AK-2).
- `{{Project}}Keys`: the window's keys (bundle AX-8), the one place a key is changed; `All` feeds the collision test and the F1 text names the same keys.
- `HelpText`: the F1 text and the embedded guide; About is the bundle's.

## Rules

1. Every control gets an `AccessibleName`; nothing speaks on an arrow key.
2. No second window (bundle AX-7.2): questions are notices.
3. Run the `accessibility-review` skill on a change here before committing, and check it with NVDA following the test plan.

## Gotchas

- Written by `tools/new-app.ps1` on {{Date}}; replace this line with the first gotcha found.
'@

# ---- the pure code, src\<Project>.Core, and its tests ----
New-TextFile "src\$Project.Core\$Project.Core.csproj" @'
<Project Sdk="Microsoft.NET.Sdk">

  <!-- {{Name}}'s pure code (docs/{{Name}}/SPEC.md section 5): no window. -->
  <PropertyGroup>
    <TargetFramework>$(AxKitDotNet)</TargetFramework>
    <RootNamespace>{{Project}}.Core</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\AxKit.Core\AxKit.Core.csproj" />
  </ItemGroup>

</Project>
'@

New-TextFile "src\$Project.Core\${short}Settings.cs" @'
using AxKit.Core;

namespace {{Project}}.Core;

/// <summary>
/// Everything {{Name}} remembers between runs (SPEC.md {{P}}-9), in <c>%APPDATA%\AxKit\{{Name}}.json</c> through the
/// bundle's <see cref="SettingsFile"/>: the font, the update check and the window's place from <see cref="WindowSettings"/>.
/// </summary>
public sealed class {{Short}}Settings : WindowSettings
{
    public static string DefaultPath => AppPaths.SettingsFile(Dispatch.Of(Dispatch.{{Constant}}).Name);

    public static {{Short}}Settings Load(string path, out string? error)
    {
        var settings = SettingsFile.Load<{{Short}}Settings>(path, out error);
        settings.SanitizeWindow();
        return settings;
    }

    public override bool Change(string path, Action<WindowSettings> change) => SettingsFile.Change<{{Short}}Settings>(path, change, sanitize: settings => settings.SanitizeWindow()); // Data written, app-settings: {{Name}}'s settings file.
}
'@

New-TextFile "src\$Project.Core\${short}Lines.cs" @'
using AxKit.Core;

namespace {{Project}}.Core;

/// <summary>What {{Name}}'s list shows (SPEC.md {{P}}-2.1): a first draft, the path it was started on or a line that says there is none.</summary>
public static class {{Short}}Lines
{
    public const string NothingOpen = "Nothing open";

    /// <summary>The list's lines: never empty, so that the list always has a line to read (AX-8.6).</summary>
    public static IReadOnlyList<string> For(string? path) => [path ?? NothingOpen];

    /// <summary>What the window holds open, for its title (bundle AX-9.6, "notes.md, {{Name}}, C:\work\notes.md"): the file or folder by its name and its path; null with nothing open, when the title is "{{Name}}" alone.</summary>
    public static Opened? Title(string? path) => path is null ? null : Opened.At(path);

    /// <summary>The list's name before its count: the name of what is open, or "{{Short}}".</summary>
    public static string Name(string? path) => Title(path)?.Name ?? "{{Short}}";
}
'@

New-TextFile "src\$Project.Core\CLAUDE.md" @'
# {{Project}}.Core, the pure code

Everything of {{Name}} that needs no window. Unit tested in `tests/{{Project}}.Tests`. The spec is `docs/{{Name}}/SPEC.md` ("SPEC.md" below); the window is `src/{{Project}}`, with its own `CLAUDE.md`. The bundle rules are in the root `CLAUDE.md`.

## Commands

```
.\test.ps1 {{Project}}
```

## Where things are

- `{{Short}}Lines` (SPEC.md {{P}}-2.1): the list's lines, what the window's title names and the list's name.
- `{{Short}}Settings` (SPEC.md {{P}}-9): the settings file, the window base's settings and nothing else yet.

## Gotchas

- Written by `tools/new-app.ps1` on {{Date}}; replace this line with the first gotcha found.
'@

New-TextFile "tests\$Project.Tests\$Project.Tests.csproj" @'
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <ProjectReference Include="..\..\src\{{Project}}.Core\{{Project}}.Core.csproj" />
  </ItemGroup>

</Project>
'@

New-TextFile "tests\$Project.Tests\${short}Tests.cs" @'
using {{Project}}.Core;

namespace {{Project}}.Tests;

/// <summary>{{Name}}'s pure code (docs/{{Name}}/SPEC.md): the list's lines, what the title names, the list's name and the settings file.</summary>
public sealed class {{Short}}Tests
{
    [Fact]
    public void The_list_always_has_a_line()
    {
        Assert.Equal([{{Short}}Lines.NothingOpen], {{Short}}Lines.For(null));
        Assert.Equal(["C:\\work\\notes.md"], {{Short}}Lines.For("C:\\work\\notes.md"));
    }

    [Fact]
    public void The_title_names_what_is_open_and_its_path_and_nothing_when_nothing_is()
    {
        Assert.Null({{Short}}Lines.Title(null));
        Assert.Equal("notes.md", {{Short}}Lines.Title("C:\\work\\notes.md")?.Name);
        Assert.Equal("C:\\work\\notes.md", {{Short}}Lines.Title("C:\\work\\notes.md")?.Path);
    }

    [Fact]
    public void The_list_is_named_by_what_is_open()
    {
        Assert.Equal("{{Short}}", {{Short}}Lines.Name(null));
        Assert.Equal("notes.md", {{Short}}Lines.Name("C:\\work\\notes.md"));
        Assert.Equal("work", {{Short}}Lines.Name("C:\\work\\"));
    }

    [Fact]
    public void A_missing_settings_file_gives_the_defaults()
    {
        // The tests' own temporary folder (tests/Shared/TempFolder.cs), which goes with the test and which test.ps1 counts.
        using var folder = new TempFolder("{{Name}}-settings");
        var settings = {{Short}}Settings.Load(Path.Combine(folder.Path, "{{Name}}.json"), out var error);
        Assert.Null(error);
        Assert.NotNull(settings);
    }
}
'@

# ---- the documents ----
New-TextFile "docs\$Name\SPEC.md" @'
# {{Name}} {{Dash}} Specification

Status: first draft written by `tools/new-app.ps1` on {{Date}}; nothing below is decided yet. Requirements are
numbered {{P}}-n.m. The bundle's rules are `docs/axKit/SPEC.md` (AX-7 accessibility, AX-8 keys); "SPEC.md" in
{{Name}}'s code means this file.

## 1. Summary

{{Name}}: {{What}}. `AxKit.exe {{Verb}} {{Args}}`, Start entry `axKit {{Name}}`, command `{{Name}}`.

## 2. Goals and non-goals

## 3. Scenarios

## 4. Functional requirements

### {{P}}-1 Start

- {{P}}-1.1 `AxKit.exe {{Verb}}` starts {{Name}} (bundle AX-1.1).

### {{P}}-2 The window

- {{P}}-2.1 The bundle's navigator with one level of lines, named with their count, the focus in it at start; its
  title is what is open, "{{Name}}" and the path, and "{{Name}}" alone with nothing open (bundle AX-9.6).

### {{P}}-7 Keys

Every key is bundle-wide (AX-8) or window-specific, in `{{Project}}Keys`. None of the window's own yet.

### {{P}}-8 Notices and announcements

### {{P}}-9 Settings

- {{P}}-9.1 `%APPDATA%\AxKit\{{Name}}.json`: the window base's settings.

## 5. Architecture

The window is `src/{{Project}}` on the bundle's navigator, `AxKit.Forms/ItemForm`; the pure code is `src/{{Project}}.Core`, tested in
`tests/{{Project}}.Tests`.

## 6. Design decisions

## 7. Open questions

## 8. Status

The unit tests, and the NVDA test plan `docs/{{Name}}/nvda-test-plan.md`.
'@

New-TextFile "docs\$Name\user-guide.md" @'
# {{Name}} user guide

{{Name}} is {{What}}, made for screen reader users.

## Install

{{Name}} is part of axKit. Installing axKit (see the axKit guide: Help, About, axKit guide) gives you a Start menu entry `axKit {{Name}}` and a console command `{{Name}}`. Any axKit window starts one too: Alt+K, Apps (or Access layers, for an access layer), {{Name}}, or its key, which F1 lists.

## Start

The window's title is "{{Name}}", with the name of what is open before it and its path after it when something is open, and the focus starts in its list.

## Use

## Menus

The menu bar is the same eight menus in every axKit window.

Each menu with its commands and their keys, as the window lists them:

<!-- menus: written by tools/guide-menus.ps1 from docs/axKit/window-commands.json; never edit by hand -->
<!-- end of the menus -->

## Settings

Options, Text sets the font and its size; Options, General the update check.

## Updates

One update brings every app of axKit up to date. {{Name}} asks for a newer axKit when it starts, unless Options, Check for updates at start is off (one switch for every app; the Microsoft Store's copy has none, since the Store updates it), and offers it in a notice where Enter and Escape keep the version you have; Help, Check for updates asks at any time.

## If something goes wrong

Options, Developer, Copy diagnostics copies what helps a bug report.

## About {{Name}}

{{Name}} is one app of axKit, by Dr. Kyle Keane (www.kylekeane.com), free software under the GNU AGPL 3. Help, About names the version, and its Licence has the terms (`NOTICE.md`).

## Disclaimer

{{Name}} comes with no warranty of any kind, and you use it at your own risk; the full disclaimer is in `NOTICE.md` (Help, About, Licence).
'@

New-TextFile "docs\$Name\nvda-test-plan.md" @'
# {{Name}} NVDA test plan

Run with NVDA before a release, after `.\run.ps1 -App {{Verb}}`. Every step says what NVDA should read; a step that reads differently is a defect. The specification is `docs/{{Name}}/SPEC.md` ({{P}}-n.m).

## 1. Start ({{P}}-1, {{P}}-2)

1. Start {{Name}}: NVDA reads the title "{{Name}} (axKit Tools: none) window" (with a file or folder open, its name first and its path after the app's: "notes.md, {{Name}}, C:\work\notes.md"), then "{{Short}}, list" and its line. Nothing else is spoken.
2. F1: the keyboard shortcuts as a notice; Escape closes it and the list has the focus again.
3. Alt+F4 closes the window without a question.
'@

New-TextFile "tests\scripts\$Name\01-start.txt" @'
# Workflow: Start {{Name}} and read its keyboard shortcuts
# {{Name}}: the window at start, F1 and its commands (docs/{{Name}}/nvda-test-plan.md section 1), run by
# tools/AxAutomate on a desktop of its own (docs/axKit/automation.md).
file home\AxKit\{{Name}}.json {"checkForUpdates": false}

# Goal: Start {{Name}} and read its keyboard shortcuts
# 1.1 The window with nothing open: the title is the app's name alone (bundle AX-9.6), the focus in the list.
start {{Verb}}
check commands
expect focus {{Short}}
expect state "title":"{{Name}}
keys f1
expect state Keyboard shortcuts
keys escape
expect focus {{Short}}
'@

# ---- the icon ----
& (Join-Path $root 'tools\make-icon.ps1') -Out (Join-Path $root "src\AxKit\$Project.ico") -Text $IconLetters -Rgb $IconRgb | Out-Null
$written.Add("src\AxKit\$Project.ico")

# ---- the registration places ----
$groups = 'GettingAround', 'Documents', 'Tools', 'Programs', 'Ai', 'Utilities'
Edit-TextFile 'src\AxKit.Core\Dispatch.cs' {
    param($text, $nl)
    # The verb constant, after the last app's.
    $text = Add-AfterLast $text $nl '^    public const string Ax\w+ = "[^"]*";' "    public const string $constant = `"$Verb`";"
    # The entry, before the first app of a later group (or at the end), so that the groups stay in order (AX-9.2).
    $start = $text.IndexOf('public static readonly IReadOnlyList<App> Apps =')
    $end = $text.IndexOf("$nl    ];", $start)
    $rank = [array]::IndexOf($groups, $Group)
    $at = $end + $nl.Length
    foreach ($entry in [regex]::Matches($text.Substring($start, $end - $start), '(?m)^        new\("[^"]+", \w+, "\w+", AppGroup\.(\w+),')) {
        if ([array]::IndexOf($groups, $entry.Groups[1].Value) -gt $rank) { $at = $start + $entry.Index; break }
    }
    $layer = if ($AccessLayerFor) { " AccessLayerFor = `"$AccessLayerFor`"," } else { '' }
    # The entry as the others are written: what the window holds and its class first (Data), then the rest, the
    # window's type among it. Data is a draft: the class of what a window holds is a privacy statement, which only the
    # app's author can make, so the draft takes the careful class of a standard app (Personal) and its words say that
    # nothing is decided; the script names it among the drafts it prints at its end.
    $data = "            Data = new(DataClass.Personal, `"$dataDraft`"),$nl"
    $line = "        new(`"$Name`", $constant, `"$Project`", AppGroup.$Group, Opens.$Opens)$nl        {$nl$data            Description = `"$Description`",$layer Icon = new(`"$IconLetters`", $($IconRgb -join ', ')), Window = WindowType.Navigator,$nl        },$nl"
    $text = $text.Insert($at, $line)
    # The usage text: the verb in the first line, the app's line before the paths, its console command and what it
    # stands for in the last sentence. Each place is found or the script stops: a place that changed its form is
    # mended here, never passed over.
    $places = [ordered]@{
        'the first line, "Usage: AxKit [...]"' = @('(Usage: AxKit \[[^\]]*)\]', "`$1|$Verb]")
        'the last command, " and <command> stand for "' = @(' and (\w+) stand for ', ", `$1 and $Name stand for ")
        'the last verb, " and AxKit <verb>; "' = @(' and (AxKit \w+); ', ", `$1 and AxKit $Verb; ")
    }
    foreach ($place in $places.Keys) {
        if ([regex]::Matches($text, $places[$place][0]).Count -ne 1) { throw "The usage text of Dispatch.cs has not one place for ${place}." }
        $text = [regex]::Replace($text, $places[$place][0], $places[$place][1])
    }
    $usageLine = ("          AxKit $Verb $argumentText").TrimEnd()
    $usageLine = $(if ($usageLine.Length -ge 38) { $usageLine + ' ' } else { $usageLine.PadRight(38) }) + "$Name, $what"
    $paths = $text.IndexOf('          AxKit <folder>  ')
    if ($paths -lt 0) { throw 'The usage line "AxKit <folder>" was not found in Dispatch.cs.' }
    $text = $text.Insert($paths, $usageLine + $nl)
    return $text
}

Edit-TextFile 'src\AxKit\Program.cs' {
    param($text, $nl)
    $text = Add-AfterLast $text $nl '^using Ax\w+;' "using $Project;"
    return Add-AfterLast $text $nl '^        \[Dispatch\.\w+\] = arguments => \w+App\.Run\(arguments\),' "        [Dispatch.$constant] = arguments => ${Project}App.Run(arguments),"
}

# The app's guide once more in AxKit.Core, for the documentation folder of Claude's working folder (ai-help.md AH-7.2).
Edit-TextFile 'src\AxKit.Core\AxKit.Core.csproj' {
    param($text, $nl)
    return Add-AfterLast $text $nl '^    <EmbeddedResource Include="\.\./\.\./docs/ax\w+/user-guide\.md" LogicalName="Guide\.ax\w+\.md" />' "    <EmbeddedResource Include=`"../../docs/$Name/user-guide.md`" LogicalName=`"Guide.$Name.md`" />"
}

# The app's window type in the components document (docs/axKit/framework.md, ComponentsTests): the navigator.
Edit-TextFile 'docs\axKit\components.json' {
    param($text, $nl)
    $found = [regex]::Matches($text, '(?m)^    \{ "app": "ax\w+", "window": [^\r\n]*\}(?=\r?$)')
    if ($found.Count -eq 0) { return $text }
    $last = $found[$found.Count - 1]
    $line = "    { `"app`": `"$Name`", `"window`": `"${short}Form`", `"type`": `"navigator`", `"note`": `"A first draft from tools/new-app.ps1.`" }"
    return $text.Insert($last.Index + $last.Length, ",$nl$line")
}

Edit-TextFile 'tests\AxKit.Tests\KeyTests.cs' {
    param($text, $nl)
    $text = Add-AfterLast $text $nl '^            \["[^"]+"\] = \w+\.\w+Keys\.All,' "            [`"$Name`"] = $Project.${Project}Keys.All,"
    $text = Add-AfterLast $text $nl '^        \["[^"]+"\] = \w+\.HelpText\.Shortcuts,' "        [`"$Name`"] = $Project.HelpText.Shortcuts,"
    # The navigator's keys that take a bundle key's place on purpose, as in every item window (AX-8.18, AX-8.19): the
    # sections on Ctrl+Shift+Up and Down, the section's edges on Ctrl+Page Up and Down. Both places are found or the
    # script stops.
    $edges = [regex]'(?<last>"ax\w+") \}(?=\r?\n\s*\.SelectMany\(window => new\[\] \{ \(window, Keys\.Control \| Keys\.PageUp\))'
    $sections = $text.IndexOf('        // Every list of the item window (AX-8.18)')
    if ($edges.Matches($text).Count -ne 1 -or $sections -lt 0) { throw 'KeyTests.cs: the overrides of the item windows were not found where the script writes them.' }
    $text = $text.Insert($sections, "        // ${Name}: the sections, as in the other item windows (AX-8.19); a list, no text.$nl        (`"$Name`", Keys.Control | Keys.Shift | Keys.Up),$nl        (`"$Name`", Keys.Control | Keys.Shift | Keys.Down),$nl")
    return $edges.Replace($text, "`${last}, `"$Name`" }")
}

# The window is on the navigator: its key table among the item windows' tables, which hold the moves of every list
# (AX-8.18, ListMoveKeysTests).
Edit-TextFile 'tests\AxKit.Tests\ListMoveKeysTests.cs' {
    param($text, $nl)
    return Add-AfterLast $text $nl '^            \["Ax\w+"\] = Ax\w+\.Ax\w+Keys\.All,' "            [`"$Project`"] = $Project.${Project}Keys.All,"
}

# The order of the apps DispatchTests expects, read again from Dispatch.Apps.
$order = (@(Get-AxKitApps $root) | ForEach-Object { "`"$($_.Name)`"" }) -join ', '
Edit-TextFile 'tests\AxKit.Tests\DispatchTests.cs' {
    param($text, $nl)
    return [regex]::Replace($text, 'Assert\.Equal\(\["ax[^\]]*\], Dispatch\.Apps\.Select\(a => a\.Name\)\);', "Assert.Equal([$order], Dispatch.Apps.Select(a => a.Name));")
}

Edit-TextFile 'src\AxKit\AxKit.csproj' {
    param($text, $nl)
    return [regex]::Replace($text, '([^<]*)</Description>', "`$1, $Description</Description>")
}

Edit-TextFile 'docs\axKit\SPEC.md' {
    param($text, $nl)
    # The verb needs no line here: AX-1.1 points at docs\axKit\apps.md, written from Dispatch.Apps. The taskbar id:
    $text = [regex]::Replace($text, '(`AxKit\.Ax\w+`)\), so the', "`$1, ``AxKit.$Project``), so the")
    # Section 3: a draft entry after the last app's.
    $section = $text.IndexOf("$nl## 4. ")
    if ($section -lt 0) { return $text }
    return $text.Insert($section - $nl.Length, "$nl- **$title** ($today, draft from tools/new-app.ps1): ``AxKit.exe $Verb $argumentText``, Start entry ``axKit $Name``, command ``$Name``: $what. Specification ``docs/$Name/SPEC.md``, guide ``docs/$Name/user-guide.md``, test plan ``docs/$Name/nvda-test-plan.md``.")
}

Edit-TextFile 'README.md' { param($text, $nl) Add-AfterLast $text $nl '^- \*\*ax\w+[^*]*\*\*: .*' "- **$title**: $what." }
Edit-TextFile 'docs\axKit\README.md' { param($text, $nl) Add-AfterLast $text $nl '^- \*\*ax\w+[^*]*\*\* is .*' "- **$title** is $what." }
# The list of the apps with their folders is docs\axKit\apps.md, written from Dispatch.Apps (tools\apps-page.ps1): the
# root CLAUDE.md points there and names no app.
& (Join-Path $root 'tools\apps-page.ps1') | Out-Null
$written.Add('docs\axKit\apps.md')
Edit-TextFile 'CHANGELOG.md' {
    param($text, $nl)
    $bullet = "- ${Name}: a new app, $what."
    $firstSection = [regex]::Match($text, '(?m)^## ')
    $heading = "## Unreleased$nl$nl"
    if ($text.Substring($firstSection.Index).StartsWith($heading)) {
        # As the section's first bullet; a blank line before the next section when the section was empty.
        $at = $firstSection.Index + $heading.Length
        $after = if ($text.Substring($at).StartsWith('## ')) { "$nl$nl" } else { $nl }
        return $text.Insert($at, $bullet + $after)
    }
    return $text.Insert($firstSection.Index, "$heading$bullet$nl$nl")
}

# ---- the solution ----
foreach ($projectFile in "src\$Project.Core\$Project.Core.csproj", "src\$Project\$Project.csproj", "tests\$Project.Tests\$Project.Tests.csproj") {
    dotnet sln (Join-Path $root 'AxKit.sln') add (Join-Path $root $projectFile) | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "dotnet sln add $projectFile failed." }
}
# dotnet sln add maps a new project's rows of the Test build, the configuration the tests and the window scripts
# build (docs\axKit\test-build.json, tools\build-kind.ps1), to Debug: each is mapped to the Test build, as every
# other project's rows are (NoTestDoorTests).
. (Join-Path $root 'tools\build-kind.ps1')
$play = Get-BuildKind 'play'
$solutionPath = Join-Path $root 'AxKit.sln'
$solutionBytes = [System.IO.File]::ReadAllBytes($solutionPath)
$solutionBom = $solutionBytes.Length -ge 3 -and $solutionBytes[0] -eq 0xEF -and $solutionBytes[1] -eq 0xBB -and $solutionBytes[2] -eq 0xBF
$solution = [System.IO.File]::ReadAllText($solutionPath)
$mapped = [regex]::Replace($solution, "(?m)^(\s*\{[0-9A-Fa-f-]+\}\.$play\|[^.]+\.(?:ActiveCfg|Build\.0) = )Debug\|", "`${1}$play|")
if ($mapped -ne $solution) { [System.IO.File]::WriteAllText($solutionPath, $mapped, (New-Object System.Text.UTF8Encoding($solutionBom))) }
$written.Add('AxKit.sln')

# ---- the lock files of the test projects ----
# Every test project restores in locked mode (tests\Directory.Build.props), and tests\AxKit.Tests references every
# project of src by a glob: until its lock file names the new projects, its build stops at the restore (NU1004). The
# one way past locked mode is NuGet's own, the restore of the solution with force-evaluate (docs\axKit\commands.md),
# which writes the new test project's lock file and the new references into the others. It changes no package:
# tools\packages.ps1 -Check, in the quick checks, says so.
dotnet restore (Join-Path $root 'AxKit.sln') --force-evaluate | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'dotnet restore AxKit.sln --force-evaluate failed: the lock files of the test projects do not name the new app yet.' }
$written.Add("tests\$Project.Tests\packages.lock.json")
$written.Add('tests\AxKit.Tests\packages.lock.json')

Write-Host "Added $Name (verb $Verb, project $Project, group $Group, opens $Opens, icon $IconLetters on $($IconRgb -join ',')). Written:"
$written | Sort-Object -Unique | ForEach-Object { Write-Host "  $_" }
Write-Host @"

Drafts to rewrite in real words: the lines of $Name in README.md, docs\axKit\README.md, docs\axKit\SPEC.md section 3,
and CHANGELOG.md; Description in its Dispatch.Apps entry (then tools\apps-page.ps1 again); the documents in docs\$Name;
for an access layer, the list of them in tests\AxKit.Tests\DispatchTests.cs and its line in PRIVACY.md.

A draft to decide, never to keep: Data in its Dispatch.Apps entry, what the window holds and the class of that. It
is a privacy statement and only yours to make. The draft says Personal, the careful class of a standard app, and its
words say that nothing is decided; a window that holds a secret is of the class Secret and says so in Holds.

Still by hand, each a check of tests\AxKit.Tests that fails until it is done (tools\check-new-app.ps1 holds this
list to what fails for a new app):
  - PrivateWindowsTests: once Data is decided, the app's name in the test's table of the classes as it stands.
  - CapabilitiesTests: the app's row in "apps" of docs\axKit\capabilities.json (sensitive, protected, itemWindow,
    overAProgram).
  - WindowSoundsTests: the window's own figure in AxKit.Core\Audio\WindowSounds.Figures, which the maintainer chooses
    by ear, or the app's name in the test's PlaysItsTypesVoice until he has.
  - AppLaunchKeysTests: the app's key (AX-8.18 rule 6). A group holds at most four apps, one block of function keys,
    and the three groups of standalone apps hold four each: a fifth needs the maintainer's decision on the groups.
  - ToolsWithheldTests: the command inventory docs\axKit\window-commands.json with the app's commands, written from
    its window by the runner's --inventory write (docs\axKit\automation.md).
  - EmbeddedTextTests: the Menus section of docs\$Name\user-guide.md, written by tools\guide-menus.ps1 from that
    inventory.

Still by hand, beside them:
  - Dispatch.Apps: ShowIn: true for an app that works in a folder (then DispatchTests' Show in list), Explorer,
    Types, OpenWith and TypeName for File Explorer and Open with, and a rule in Dispatch.Decide if a path alone
    should open $Name (AX-1.2).
  - docs\axKit\SPEC.md's summary sentence; docs\axKit\README.md's Start entries and commands; run.ps1's
    examples; install.ps1's header comment; docs\axKit\plan.md's Still to come, if $Name was there.
  - A background app (a hotkey, as axOpen and axClipboard): install.ps1's `$background table and run.ps1's restart.
  - KeyTests: the known keys and the overrides, when the window's keys meet another window's.
  - The lock files tests\$Project.Tests\packages.lock.json and tests\AxKit.Tests\packages.lock.json were written by
    the restore above: commit both with the rest, after .\tools\packages.ps1 -Check.
  - Then: a build into a scratch folder, .\test.ps1, the window script tests\scripts\$Name\01-start.txt on a desktop
    of its own (.\tools\run-scripts.ps1), the accessibility-review skill, the NVDA test plan.
"@
