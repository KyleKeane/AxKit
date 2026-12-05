using AxChatLocal.Core;
using AxKit.TestShared;

namespace AxChatLocal.Tests;

/// <summary>
/// Where Install llama.cpp now finds the server (<see cref="LlamaInstall"/>, SPEC.md CH-10.1): directly inside the one
/// folder of winget's packages named for llama.cpp's package, never elsewhere, never through a link. Each test is a
/// made-up local application data folder of its own; nothing of the user's is read.
/// </summary>
public sealed class LlamaInstallTests : IDisposable
{
    private readonly TempFolder _temp = new("axChatLocal");

    public void Dispose() => _temp.Dispose();

    /// <summary>A package folder of that name under the test's folder, with the server program in it when asked.</summary>
    private string Package(string name, bool withServer = true)
    {
        var folder = Path.Combine(LlamaInstall.PackagesFolder(_temp.Path), name);
        Directory.CreateDirectory(folder);
        if (withServer)
        {
            File.WriteAllText(Path.Combine(folder, "llama-server.exe"), "not a program");
        }

        return folder;
    }

    [Fact]
    public void The_server_in_the_package_folder_of_winget_s_own_source_is_found()
    {
        var folder = Package("ggml.llamacpp_Microsoft.Winget.Source_8wekyb3d8bbwe");

        Assert.Equal(Path.Combine(folder, "llama-server.exe"), LlamaInstall.ServerIn(_temp.Path));
        Assert.True(LlamaInstall.PackageIn(_temp.Path));
        Assert.Equal(Path.Combine(_temp.Path, "Microsoft", "WinGet", "Packages"), LlamaInstall.PackagesFolder(_temp.Path));
    }

    [Fact]
    public void No_package_folder_or_no_folder_of_packages_is_none()
    {
        Assert.Null(LlamaInstall.ServerIn(_temp.Path));
        Assert.False(LlamaInstall.PackageIn(_temp.Path));

        Package("Git.Git_Microsoft.Winget.Source_8wekyb3d8bbwe");
        Assert.Null(LlamaInstall.ServerIn(_temp.Path));
        Assert.False(LlamaInstall.PackageIn(_temp.Path));
    }

    [Fact]
    public void A_package_folder_without_the_server_is_an_install_whose_server_is_not_found()
    {
        var folder = Package("ggml.llamacpp_Microsoft.Winget.Source_8wekyb3d8bbwe", withServer: false);
        // Deeper than the folder itself is not looked in.
        Directory.CreateDirectory(Path.Combine(folder, "bin"));
        File.WriteAllText(Path.Combine(folder, "bin", "llama-server.exe"), "not a program");
        // A folder of the program's name is no program.
        Directory.CreateDirectory(Path.Combine(Package("ggml.llamacpp_other", withServer: false), "llama-server.exe"));

        Assert.Null(LlamaInstall.ServerIn(_temp.Path));
        Assert.True(LlamaInstall.PackageIn(_temp.Path));
    }

    [Fact]
    public void Two_package_folders_with_the_server_are_none_since_none_is_better_than_a_guess()
    {
        Package("ggml.llamacpp_Microsoft.Winget.Source_8wekyb3d8bbwe");
        Package("ggml.llamacpp_SomeoneElse.Source");

        Assert.Null(LlamaInstall.ServerIn(_temp.Path));
        Assert.True(LlamaInstall.PackageIn(_temp.Path));
    }

    [Fact]
    public void Of_two_package_folders_the_one_that_holds_the_server_is_taken()
    {
        Package("ggml.llamacpp_Old.Source", withServer: false);
        var folder = Package("ggml.llamacpp_Microsoft.Winget.Source_8wekyb3d8bbwe");

        Assert.Equal(Path.Combine(folder, "llama-server.exe"), LlamaInstall.ServerIn(_temp.Path));
    }

    [Fact]
    public void A_name_that_only_starts_alike_is_another_package()
    {
        // The id ends at the underscore: ggml.llamacpp2 and ggml.llamacppx are other packages.
        Package("ggml.llamacpp2_Microsoft.Winget.Source_8wekyb3d8bbwe");
        Package("ggml.llamacppx_Microsoft.Winget.Source_8wekyb3d8bbwe");
        Package("ggml.llamacpp");

        Assert.Null(LlamaInstall.ServerIn(_temp.Path));
        Assert.False(LlamaInstall.PackageIn(_temp.Path));
    }

    [Fact]
    public void A_package_folder_that_is_a_link_is_passed_over()
    {
        // A junction, which needs no privilege (a symbolic link does), to a folder outside winget's that holds a server.
        var outside = Path.Combine(_temp.Path, "outside");
        Directory.CreateDirectory(outside);
        File.WriteAllText(Path.Combine(outside, "llama-server.exe"), "not a program");
        Directory.CreateDirectory(LlamaInstall.PackagesFolder(_temp.Path));
        var link = Path.Combine(LlamaInstall.PackagesFolder(_temp.Path), "ggml.llamacpp_Microsoft.Winget.Source_8wekyb3d8bbwe");
        if (!MakeJunction(link, outside))
        {
            // This computer makes no junction: nothing to check.
            return;
        }

        try
        {
            Assert.True(File.Exists(Path.Combine(link, "llama-server.exe")));
            Assert.Null(LlamaInstall.ServerIn(_temp.Path));
            Assert.False(LlamaInstall.PackageIn(_temp.Path));
        }
        finally
        {
            // The junction itself, never what it leads to.
            Directory.Delete(link);
        }
    }

    /// <summary>A junction made with cmd's mklink /J; false when it could not be made (as AxKit.Tests' McpTests make one).</summary>
    private static bool MakeJunction(string link, string target)
    {
        try
        {
            var start = new System.Diagnostics.ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"))
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            start.ArgumentList.Add("/c");
            start.ArgumentList.Add("mklink");
            start.ArgumentList.Add("/J");
            start.ArgumentList.Add(link);
            start.ArgumentList.Add(target);
            // Outside call, program, Windows: cmd.exe's mklink /J, a junction under the test's own temporary folder,
            // removed by the test that made it (a test's program, never in src).
            using var process = System.Diagnostics.Process.Start(start);
            if (process is null || !process.WaitForExit(10_000))
            {
                return false;
            }

            return process.ExitCode == 0 && Directory.Exists(link);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            return false;
        }
    }
}
