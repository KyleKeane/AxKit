using System.Text.RegularExpressions;

namespace AxKit.Tests;

/// <summary>
/// axFile's and axMedia's logs hold no names of files or folders (docs/axFile/SPEC.md AF-8.2, docs/axMedia/SPEC.md
/// AM-7.2): an exception handed to <c>Log.Error</c> is written whole, and the message of a folder or file that could not
/// be read names its path. So in their four folders no <c>Log.Error</c> takes an exception: a line logs the
/// exception's type, as axFile's watch of the folder does. Read off the sources, as <see cref="RowsInHandTests"/> reads
/// them. That a denied folder's path stays out of the log is shown by axMedia's <c>MediaFolderTests</c>.
/// </summary>
[Trait("Holds", "user-privacy")]
public sealed partial class FolderReadLogTests
{
    /// <summary>The folders whose logs hold no names of files.</summary>
    private static readonly string[] Folders = ["AxFile", "AxFile.Core", "AxMedia", "AxMedia.Core"];

    /// <summary><c>Log.Error</c> with a second argument: after the message (a string, verbatim or interpolated, or anything without a comma or a parenthesis), a comma.</summary>
    [GeneratedRegex(@"\bLog\s*\.\s*Error\s*\(\s*(?:\$?@?""(?:[^""\\]|\\.)*""|[^,()""])*,")]
    private static partial Regex WithException();

    /// <summary>The check is itself checked: an exception handed over is found, a line with the type alone is not.</summary>
    [Theory]
    [InlineData("Log.Error(\"A folder could not be read for the queue\", ex);", true)]
    [InlineData("Log.Error($\"The player failed, {reason}\", exception);", true)]
    [InlineData("Log . Error ( message , ex );", true)]
    [InlineData("Log.Error($\"A folder could not be read for the queue ({ex.GetType().Name})\");", false)]
    [InlineData("Log.Error(\"The player failed, and the file stays\");", false)]
    [InlineData("Log.Error($\"The player failed: {reason}\");", false)]
    public void The_check_finds_an_exception_handed_to_the_log(string line, bool found) => Assert.Equal(found, WithException().IsMatch(line));

    [Fact]
    public void No_log_line_of_axFile_or_axMedia_takes_an_exception_whole()
    {
        var root = SourceTexts.RepositoryRoot();
        var separator = Path.DirectorySeparatorChar;
        var offenders = new List<string>();
        foreach (var folder in Folders)
        {
            foreach (var file in Directory.GetFiles(Path.Combine(root, "src", folder), "*.cs", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(root, file);
                if (relative.Contains($"{separator}obj{separator}", StringComparison.Ordinal) || relative.Contains($"{separator}bin{separator}", StringComparison.Ordinal))
                {
                    continue;
                }

                var number = 0;
                foreach (var line in File.ReadLines(file))
                {
                    number++;
                    if (!line.TrimStart().StartsWith("//", StringComparison.Ordinal) && WithException().IsMatch(line))
                    {
                        offenders.Add($"{relative}:{number}: {line.Trim()}");
                    }
                }
            }
        }

        Assert.True(offenders.Count == 0, "An exception handed to the log names its path, and axFile's and axMedia's logs hold no names of files (AF-8.2, AM-7.2): log its type alone, ex.GetType().Name. " + string.Join("; ", offenders));
    }
}
