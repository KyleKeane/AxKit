using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// No tracked text file keeps a line a merge left (CLAUDE.md rule 7): a line that starts with seven less-than or seven
/// greater-than signs and a space, the pattern <c>tools/bring.ps1</c> tests the files it brings for, at that moment
/// only. One such line stood committed in the events notes until 2026-12-23. Every text file git tracks is read
/// (<see cref="StackTests.TrackedFiles"/>); the pattern is written with counts, so that this file holds no line it
/// would refuse.
/// </summary>
[Trait("Holds", "git")]
public sealed partial class MergeMarkerTests
{
    [GeneratedRegex(@"^(?:<{7}|>{7}) ")]
    private static partial Regex MergeMarker();

    [Fact]
    public void No_tracked_file_keeps_a_line_a_merge_left()
    {
        var root = SourceTexts.RepositoryRoot();
        var offenders = new List<string>();
        var read = 0;
        foreach (var file in StackTests.TrackedFiles(root))
        {
            var path = Path.Combine(root, file.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path))
            {
                continue;
            }

            var bytes = File.ReadAllBytes(path);
            if (Array.IndexOf(bytes, (byte)0) >= 0)
            {
                // A file with a NUL byte is no text (git's own rule of thumb): an icon, a recording.
                continue;
            }

            read++;
            var lines = File.ReadAllLines(path);
            for (var i = 0; i < lines.Length; i++)
            {
                if (MergeMarker().IsMatch(lines[i]))
                {
                    offenders.Add($"{file.Replace('\\', '/')}:{i + 1}");
                }
            }
        }

        Assert.True(offenders.Count == 0,
            "A line a merge left (seven angle brackets and a space at its start): settle the merge and take the line out: " + string.Join("; ", offenders));
        Assert.True(read > 0, "No tracked text file was read: the list of tracked files no longer fits the repository.");
    }
}
