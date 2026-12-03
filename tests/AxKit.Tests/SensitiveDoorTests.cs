using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// A sensitive window's door of axKit Tools (docs/axKit/mcp.md MC-4.6) opens one way only: the user's answer to the
/// notice "Open this window to axKit Tools?", shown by the menu item in that window. No command line option,
/// environment variable, settings member, debug switch, compile symbol or tool call opens it; a test opens it as the
/// user does, with the menu and a key, on a desktop of its own (tests/scripts/mcp/09-sensitive-door.txt). Read in the
/// sources, since a way in that nobody meant is what the test is for.
/// </summary>
public sealed partial class SensitiveDoorTests
{
    private const string Opener = "OpenSensitiveDoor(";

    [Fact]
    public void The_door_opens_only_from_the_answer_of_its_notice()
    {
        var root = SourceTexts.RepositoryRoot();
        var calls = new List<string>();
        foreach (var file in SourceFiles(root))
        {
            var lines = File.ReadAllLines(file);
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var code = line.TrimStart();
                if (code.StartsWith("///", StringComparison.Ordinal) || code.StartsWith("//", StringComparison.Ordinal) || !line.Contains(Opener, StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.Contains("internal void " + Opener, StringComparison.Ordinal))
                {
                    continue;
                }

                calls.Add($"{Path.GetRelativePath(root, file)}:{i + 1}: {code}");
            }
        }

        var call = Assert.Single(calls);
        Assert.True(call.StartsWith(Path.Combine("src", "AxKit.Forms", "AiToolsSetup.cs") + ":", StringComparison.Ordinal), $"AxKitForm.OpenSensitiveDoor is called only by AiToolsSetup.OpenThisWindow, the answer of its notice; found: {call}");

        // Inside OpenThisWindow, and inside the action of a choice of its notice.
        var setup = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AiToolsSetup.cs")).ReplaceLineEndings("\n");
        var start = setup.IndexOf("public void OpenThisWindow()", StringComparison.Ordinal);
        var end = setup.IndexOf("\n    }\n", start, StringComparison.Ordinal);
        var body = setup[start..end];
        Assert.True(body.Contains(Opener, StringComparison.Ordinal), "AxKitForm.OpenSensitiveDoor must be called from AiToolsSetup.OpenThisWindow");
        Assert.Contains("new Notice(\"Open this window to axKit Tools?\"", body, StringComparison.Ordinal);
        Assert.Contains("() => Open(ToolsAccess.Read)", body, StringComparison.Ordinal);
        Assert.Contains("() => Open(ToolsAccess.ReadAndControl)", body, StringComparison.Ordinal);

        // And OpenThisWindow from the menu item alone.
        var menuCalls = SourceFiles(root).Sum(file => Regex.Matches(File.ReadAllText(file), @"\.OpenThisWindow\(\)").Count);
        Assert.Equal(1, menuCalls);
    }

    [Fact]
    public void Nothing_but_the_two_methods_sets_the_door()
    {
        var root = SourceTexts.RepositoryRoot();
        var form = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AxKitForm.Mcp.cs"));
        // Two writes: the open (the access answered) and the close (None).
        Assert.Equal(2, DoorWrite().Matches(form).Count);
        Assert.Contains("_sensitiveDoor = (int)access;", form, StringComparison.Ordinal);
        Assert.Contains("_sensitiveDoor = (int)ToolsAccess.None;", form, StringComparison.Ordinal);
        foreach (var file in SourceFiles(root).Where(file => !file.EndsWith("AxKitForm.Mcp.cs", StringComparison.Ordinal)))
        {
            Assert.False(File.ReadAllText(file).Contains("_sensitiveDoor", StringComparison.Ordinal), $"{Path.GetRelativePath(root, file)} names the door's field, which is AxKitForm.Mcp.cs's alone");
        }
    }

    [Fact]
    public void No_environment_variable_start_option_or_symbol_decides_the_door()
    {
        // The files where the door is kept, opened and asked: none reads the environment, the command line, a test
        // run's flag or a compile symbol. AddToClaudeCode's refusal in a test run (AutomationEnvironment.Requested) only
        // refuses; it is checked to stay outside the door's methods.
        var root = SourceTexts.RepositoryRoot();
        foreach (var name in new[] { "AxKitForm.Mcp.cs", "McpChannel.cs" })
        {
            var text = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", name));
            foreach (var sign in new[] { "GetEnvironmentVariable", "GetCommandLineArgs", "StartupOptions", "AutomationEnvironment", "#if" })
            {
                Assert.False(text.Contains(sign, StringComparison.Ordinal), $"src/AxKit.Forms/{name} uses {sign}: nothing but the user's answer in the window decides a sensitive window's door");
            }
        }

        var setup = File.ReadAllText(Path.Combine(root, "src", "AxKit.Forms", "AiToolsSetup.cs")).ReplaceLineEndings("\n");
        var start = setup.IndexOf("public void OpenThisWindow()", StringComparison.Ordinal);
        var end = setup.IndexOf("public void AddToClaudeCode()", StringComparison.Ordinal);
        var door = setup[start..end];
        foreach (var sign in new[] { "GetEnvironmentVariable", "GetCommandLineArgs", "StartupOptions", "AutomationEnvironment", "#if" })
        {
            Assert.False(door.Contains(sign, StringComparison.Ordinal), $"AiToolsSetup's door methods use {sign}");
        }

        // No settings member names it: the file of axKit Tools holds the standard apps alone.
        var access = File.ReadAllText(Path.Combine(root, "src", "AxKit.Core", "Mcp", "McpAccess.cs"));
        Assert.DoesNotContain("SensitiveDoor", access, StringComparison.Ordinal);
    }

    private static IEnumerable<string> SourceFiles(string root) =>
        Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal)
                && !file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal));

    [GeneratedRegex(@"_sensitiveDoor\s*=[^=]")]
    private static partial Regex DoorWrite();
}
