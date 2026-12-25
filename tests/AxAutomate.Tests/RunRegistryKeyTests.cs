using AxAutomate.Core;
using AxKit.Core;
using Microsoft.Win32;

namespace AxAutomate.Tests;

/// <summary>
/// The runner deletes the registry key of the run's own mark when the run ends, and no other: a test parent key of its own
/// stands in for <c>Software\AxKit\Runs</c>, so that no real key is touched.
/// </summary>
public sealed class RunRegistryKeyTests : IDisposable
{
    private readonly string _parent = @"Software\AxKit\RunRegistryKeyTests-" + Guid.NewGuid().ToString("N");

    public void Dispose() => Registry.CurrentUser.DeleteSubKeyTree(_parent, throwOnMissingSubKey: false);

    [Fact]
    public void The_key_of_the_runs_mark_is_deleted_with_what_is_under_it_and_no_other()
    {
        var home = @"C:\fake-run-one\home";
        var other = @"C:\fake-run-two\home";
        using (var key = Registry.CurrentUser.CreateSubKey(_parent + @"\" + AppPaths.MarkOf(home) + @"\Startup\User"))
        {
            key.SetValue("x", 1);
        }

        Registry.CurrentUser.CreateSubKey(_parent + @"\" + AppPaths.MarkOf(other)).Dispose();

        Assert.True(RunRegistryKey.Delete(home, _parent));

        using var parent = Registry.CurrentUser.OpenSubKey(_parent)!;
        Assert.Null(parent.OpenSubKey(AppPaths.MarkOf(home)));
        Assert.NotNull(parent.OpenSubKey(AppPaths.MarkOf(other)));
    }

    [Fact]
    public void A_missing_key_or_parent_is_no_error()
    {
        Assert.False(RunRegistryKey.Delete(@"C:\fake-run-three\home", _parent));
        Registry.CurrentUser.CreateSubKey(_parent).Dispose();
        Assert.False(RunRegistryKey.Delete(@"C:\fake-run-three\home", _parent));
    }
}
