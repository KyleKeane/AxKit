using AxKit.Core;
using AxKit.Core.Mcp;

namespace AxKit.Tests;

/// <summary>
/// The two messages of <see cref="McpAccess.Change"/> when nothing was written (docs/axKit/mcp.md MC-6.4): its own
/// words for a file that was read and holds no JSON object (<see cref="McpAccess.NoObject"/>), and the words that say to
/// try again (<see cref="McpAccess.NotWritten"/>) when the file's mutex was not had, whatever the file holds, since the
/// question of what it holds is asked under that mutex (<c>SettingsFile.HoldsNoObject</c>).
/// </summary>
public sealed class McpAccessChangeTests
{
    [Fact]
    public void An_empty_file_is_left_as_it_was_with_the_words_of_no_object()
    {
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", string.Empty);
        var thrown = Assert.Throws<IOException>(() => McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxDown, ToolsAccess.Read)));
        Assert.Equal(McpAccess.NoObject, thrown.Message);
        Assert.Equal(string.Empty, File.ReadAllText(file));
    }

    [Fact]
    public void A_file_that_is_an_array_is_left_as_it_was_with_the_words_of_no_object()
    {
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", """[{ "apps": {} }]""");
        var thrown = Assert.Throws<IOException>(() => McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxDown, ToolsAccess.Read)));
        Assert.Equal(McpAccess.NoObject, thrown.Message);
        Assert.Equal("""[{ "apps": {} }]""", File.ReadAllText(file));
    }

    [Fact]
    public void A_file_whose_mutex_is_held_elsewhere_gets_the_words_that_say_to_try_again()
    {
        // Another window is changing the file: the change waits for the mutex and gives up, and the file is not read
        // outside it, so even an empty file gets the words that say to try again, never those of no object.
        using var temp = new TempFolder("axkit-tests");
        var file = temp.File("mcp.json", string.Empty);
        using var taken = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var holder = new Thread(() =>
        {
            using var mutex = new Mutex(false, SettingsFile.MutexName(file));
            mutex.WaitOne();
            taken.Set();
            release.Wait();
            mutex.ReleaseMutex();
        });
        holder.Start();
        try
        {
            Assert.True(taken.Wait(TimeSpan.FromSeconds(10)));
            var thrown = Assert.Throws<IOException>(() => McpAccess.Change(file, all => McpAccess.With(all, Dispatch.AxDown, ToolsAccess.Read)));
            Assert.Equal(McpAccess.NotWritten, thrown.Message);
            Assert.Equal(string.Empty, File.ReadAllText(file));
        }
        finally
        {
            release.Set();
            holder.Join();
        }
    }
}
