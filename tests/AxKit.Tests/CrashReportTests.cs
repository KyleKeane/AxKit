using System.Reflection;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// Security rule SR-124, beside axPass's SR-85 (docs/axKit/SPEC.md AX-11.14a; the data audit of 2026-12-25, D-5): every
/// app that holds a secret in memory asks Windows to leave the heap out of its crash report, through the one shared piece
/// (<c>AxKit.Core/CrashReport</c>, moved unchanged from axPass's entry point; the piece itself and axPass's call are
/// held by <c>AxPass.Tests/PassWindowTests</c>). The apps are those whose line of <see cref="Dispatch.Apps"/> says so:
/// the sensitive ones and the ones that state a secret in memory. Each of them calls the piece as the first statement
/// of its <c>Run</c>, before <c>AppHost.Run</c> makes anything; nothing else calls the piece or Windows for it. Read
/// off the sources: the call cannot be made in a test without changing the test process's own crash reporting.
/// </summary>
[Trait("Holds", "secrets")]
public sealed class CrashReportTests
{
    private const string Rule = "Security rule SR-124: Every other app that holds a secret in memory asks Windows to leave the heap out of its crash report";

    /// <summary>The source of a file of the repository, its line breaks as "\n".</summary>
    private static string Source(string file) =>
        File.ReadAllText(Path.Combine(SourceTexts.RepositoryRoot(), file.Replace('/', Path.DirectorySeparatorChar))).ReplaceLineEndings("\n");

    /// <summary>The lines of a text with its comments and blank lines taken out, each trimmed.</summary>
    private static List<string> Statements(string text) =>
        Regex.Replace(text, @"//[^\n]*", string.Empty).Split('\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToList();

    /// <summary>The name of the constant of <see cref="Dispatch"/> that holds a verb, "AxClipboard" for axClipboard's, or null for a verb no constant holds.</summary>
    private static string? VerbConstant(string verb) =>
        typeof(Dispatch).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.IsLiteral && field.FieldType == typeof(string) && (string?)field.GetRawConstantValue() == verb)
            .Select(field => field.Name)
            .FirstOrDefault();

    /// <summary>
    /// The problems of an app's entry point: the file is the app's (its <c>Name</c> is read from the app's row of
    /// <see cref="Dispatch.Apps"/>, found by the constant of its verb), and its <c>Run</c>'s first statement asks the
    /// shared piece.
    /// </summary>
    private static List<string> EntryProblems(string source, string? constant)
    {
        var problems = new List<string>();
        if (constant is null)
        {
            problems.Add("no constant of Dispatch holds the app's verb");
        }
        else if (!source.Contains($"public static readonly string Name = Dispatch.Of(Dispatch.{constant}).Name;", StringComparison.Ordinal))
        {
            problems.Add($"the file's Name is not read from Dispatch.{constant}'s row");
        }

        var run = Regex.Match(source, @"public static void Run\(string\[\] args\)\n\s*\{\n(?<body>(?:.*\n)*?)\s*AppHost\.");
        var before = run.Success ? Statements(run.Groups["body"].Value) : null;
        if (before is null || !before.SequenceEqual(["CrashReport.LeaveHeapOut();"]))
        {
            problems.Add("Run does not ask CrashReport.LeaveHeapOut() alone before AppHost");
        }

        return problems;
    }

    [Fact]
    public void Every_app_that_asks_calls_the_piece_first_in_its_Run()
    {
        foreach (var app in Dispatch.Apps.Where(app => app.LeavesMemoryOutOfCrashReport))
        {
            var problems = EntryProblems(Source($"src/{app.Project}/{app.Project}App.cs"), VerbConstant(app.Verb));
            Assert.True(problems.Count == 0, $"{Rule}: {app.Name}: " + string.Join("; ", problems));
        }

        // Planted: the call after the host, a statement before it, another app's file, the name written out, a verb
        // no constant holds, an expression body.
        const string clip = nameof(Dispatch.AxClipboard);
        Assert.Equal(clip, VerbConstant(Dispatch.AxClipboard));
        Assert.Null(VerbConstant("no app's verb"));
        const string entry = "public static class AxClipboardApp\n{\n    public static readonly string Name = Dispatch.Of(Dispatch.AxClipboard).Name;\n\n    public static void Run(string[] args)\n    {\n        // why\n        CrashReport.LeaveHeapOut();\n        AppHost.Run(Name, Name, Usage, args, arguments => null);\n    }\n}\n";
        Assert.Empty(EntryProblems(entry, clip));
        Assert.Equal(["Run does not ask CrashReport.LeaveHeapOut() alone before AppHost"], EntryProblems(entry.Replace("        CrashReport.LeaveHeapOut();\n", "        Log.UseApp(\"x\");\n", StringComparison.Ordinal), clip));
        Assert.Equal(["Run does not ask CrashReport.LeaveHeapOut() alone before AppHost"], EntryProblems(entry.Replace("        // why\n", "        Log.UseApp(\"x\");\n", StringComparison.Ordinal), clip));
        Assert.Equal(["the file's Name is not read from Dispatch.AxList's row"], EntryProblems(entry, nameof(Dispatch.AxList)));
        Assert.Equal(["the file's Name is not read from Dispatch.AxClipboard's row"], EntryProblems(entry.Replace("public static readonly string Name = Dispatch.Of(Dispatch.AxClipboard).Name;", "public const string Name = \"axClipboard\";", StringComparison.Ordinal), clip));
        Assert.Equal(["no constant of Dispatch holds the app's verb"], EntryProblems(entry, null));
        Assert.Equal(["Run does not ask CrashReport.LeaveHeapOut() alone before AppHost"], EntryProblems("public static readonly string Name = Dispatch.Of(Dispatch.AxClipboard).Name;\npublic static void Run(string[] args) =>\n    AppHost.Run(Name, Name, Usage, args, arguments => null);\n", clip));
    }

    [Fact]
    public void Nothing_else_asks_Windows_or_the_piece()
    {
        var root = SourceTexts.RepositoryRoot();
        var files = Directory.GetFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(root, file).Replace(Path.DirectorySeparatorChar, '/'))
            .Where(file => !file.Contains("/obj/", StringComparison.Ordinal) && !file.Contains("/bin/", StringComparison.Ordinal))
            .ToList();
        var asking = Dispatch.Apps.Where(app => app.LeavesMemoryOutOfCrashReport).Select(app => $"src/{app.Project}/{app.Project}App.cs").Order(StringComparer.Ordinal);
        Assert.Equal(["src/AxKit.Core/CrashReport.cs"], files.Where(file => Statements(Source(file)).Any(line => Regex.IsMatch(line, @"\bWerSetFlags\b"))));
        Assert.Equal(asking, files.Where(file => Statements(Source(file)).Any(line => line.Contains("CrashReport.LeaveHeapOut(", StringComparison.Ordinal))).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void The_apps_that_ask_are_the_sensitive_ones_and_those_that_state_a_secret_in_memory()
    {
        Assert.Equal(["axClipboard", "axList", "axTerminal", "axPass", "axChatLocal", "axMCP"], Dispatch.Apps.Where(app => app.LeavesMemoryOutOfCrashReport).Select(app => app.Name));
        foreach (var app in Dispatch.Apps)
        {
            Assert.True(!app.Sensitive || app.LeavesMemoryOutOfCrashReport, $"{Rule}: {app.Name} is sensitive and does not ask.");
            // A sensitive app's whole content is secret: it states no secret apart (Dispatch.App.SecretInMemory).
            Assert.True(app.SecretInMemory is null || (!app.Sensitive && app.SecretInMemory.Trim().Length > 0), $"{app.Name}: SecretInMemory is for a standard app, in words.");
        }
    }
}
