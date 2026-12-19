using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// The log of axKit Tools rolls over like every other log (<see cref="LogRoll"/>): past a megabyte it becomes
/// <c>mcp-audit.old.log</c> and a new file begins with the line being written; a roll that cannot be made never loses the
/// line and never throws. Each test works in a folder of its own under the temporary folder.
/// </summary>
public sealed class McpAuditRollTests
{
    private const string Invented = "2026-01-02 03:04:05  A client (a program)  axkit_apps  args 0123456789abcdef  done";

    [Fact]
    public void A_full_log_becomes_the_old_one_and_a_new_one_starts_with_the_line()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        File.WriteAllText(path, new string('x', (int)LogRoll.Bytes + 1));

        McpAudit.Append(path, Invented);

        Assert.Equal(Invented + Environment.NewLine, File.ReadAllText(path));
        Assert.Equal(LogRoll.Bytes + 1, new FileInfo(Path.Combine(temp.Path, "mcp-audit.old.log")).Length);
    }

    [Fact]
    public void An_old_file_already_there_is_replaced()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        var old = Path.Combine(temp.Path, "mcp-audit.old.log");
        File.WriteAllText(old, "an older log");
        File.WriteAllText(path, new string('x', (int)LogRoll.Bytes + 1));

        McpAudit.Append(path, Invented);

        Assert.Equal(LogRoll.Bytes + 1, new FileInfo(old).Length);
    }

    [Fact]
    public void A_log_under_the_size_is_appended_to_as_it_is()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");

        McpAudit.Append(path, Invented);
        McpAudit.Append(path, Invented);

        Assert.Equal(Invented + Environment.NewLine + Invented + Environment.NewLine, File.ReadAllText(path));
        Assert.False(File.Exists(Path.Combine(temp.Path, "mcp-audit.old.log")));
    }

    [Fact]
    public void A_roll_that_cannot_be_made_leaves_the_line_written_and_throws_nothing()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        var old = Path.Combine(temp.Path, "mcp-audit.old.log");
        File.WriteAllText(old, "an older log");
        File.WriteAllText(path, new string('x', (int)LogRoll.Bytes + 1));

        // The old file is held by another process, as a window that is reading it would hold it.
        using (new FileStream(old, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            McpAudit.Append(path, Invented);
        }

        Assert.EndsWith(Invented + Environment.NewLine, File.ReadAllText(path));
        Assert.Equal("an older log", File.ReadAllText(old));
    }

    [Fact]
    public void A_roll_while_another_writer_has_the_file_open_loses_no_line_and_throws_nothing()
    {
        using var temp = new TempFolder("mcp-audit-roll-tests");
        var path = Path.Combine(temp.Path, "mcp-audit.log");
        File.WriteAllText(path, new string('x', (int)LogRoll.Bytes + 1));

        // The other writer holds the file as File.AppendAllText does (others may read it, none may move it).
        using (var other = new FileStream(path, FileMode.Append, FileAccess.Write, FileShare.Read))
        {
            LogRoll.IfFull(path);
            other.Write("the other writer's line\r\n"u8);
        }

        Assert.False(File.Exists(Path.Combine(temp.Path, "mcp-audit.old.log")));
        Assert.EndsWith("the other writer's line\r\n", File.ReadAllText(path));
    }

    [Fact]
    public void The_lines_form_is_unchanged()
    {
        var line = McpAudit.Line(new DateTime(2026, 1, 2, 3, 4, 5), "A client", "a program", "axkit_apps", "{}", "done");

        Assert.Equal($"2026-01-02 03:04:05  A client (a program)  axkit_apps  args {McpAudit.Hash("{}")}  done", line);
    }
}
