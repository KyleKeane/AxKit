using System.Diagnostics;
using System.Runtime.InteropServices;
using AxChat.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// The program started is the approved file, and stays it (SPEC.md CH-10.6; the second look at C3, H1, H2, H5): the
/// file's identity and the identity of a process's image (<see cref="ProgramFile"/>); the server started suspended
/// from the held file's own path, checked, put into its job and then let run (<see cref="ServerProcess.StartApproved"/>),
/// the reviewer's junction swap (probe3) among them; the file held for the server's whole life; a process of the job
/// that hides its program from the watchdog. The programs are copies of Windows' own: cmd.exe, which waits on its
/// console whatever it is given, and whoami.exe, which ends at once; no server, nothing on the network.
/// </summary>
public sealed class ApprovedStartTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat-start");

    public void Dispose() => _temp.Dispose();

    private static string System32(string name) => Path.Combine(Environment.SystemDirectory, name);

    private static Dictionary<string, string> Clean() =>
        LlamaServer.Environment(Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Select(entry => new KeyValuePair<string, string?>((string)entry.Key, entry.Value as string)), "fixture-key-not-secret");

    /// <summary>A copy of a program of Windows' as llama-server.exe in a folder of its own.</summary>
    private string Copy(string folder, string program)
    {
        var path = Path.Combine(_temp.Path, folder, "llama-server.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.Copy(System32(program), path);
        return path;
    }

    private LaunchPlan Plan(string program) => new(program, 50124, _temp.Path, Path.Combine(_temp.Path, "none.ini"), 1);

    private static FileIdentity IdentityOfFile(string path)
    {
        using var file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return ProgramFile.IdentityOf(file)!;
    }

    [Fact]
    public void A_file_is_the_same_through_any_path_and_another_through_a_copy()
    {
        var program = Copy("A", "whoami.exe");
        var copy = Copy("B", "whoami.exe");

        Assert.Equal(IdentityOfFile(program), IdentityOfFile(Path.Combine(_temp.Path, "A", ".", "llama-server.exe")));
        Assert.NotEqual(IdentityOfFile(program), IdentityOfFile(copy));
        Assert.Equal(32, IdentityOfFile(program).Id.Length);
    }

    [Fact]
    public void The_image_of_a_process_is_the_file_it_runs()
    {
        Assert.Equal(IdentityOfFile(Environment.ProcessPath!), ProgramFile.ImageOf(Environment.ProcessId));
        Assert.Null(ProgramFile.ImageOf(-4));
    }

    [Theory]
    [InlineData(@"\\?\C:\llama\llama-server.exe", @"C:\llama\llama-server.exe")]
    [InlineData(@"\\?\UNC\server\share\llama-server.exe", @"\\server\share\llama-server.exe")]
    [InlineData(@"\\?\Volume{0}\llama-server.exe", @"\\?\Volume{0}\llama-server.exe")]
    [InlineData(@"C:\llama\llama-server.exe", @"C:\llama\llama-server.exe")]
    public void A_final_path_is_started_as_a_plain_path(string final, string started) =>
        Assert.Equal(started, ProgramFile.StartPath(final));

    [Fact]
    public void The_environment_goes_to_Windows_sorted_and_ended_by_two_nulls()
    {
        var block = new string(ServerProcess.EnvironmentBlock(new Dictionary<string, string> { ["windir"] = @"C:\Windows", ["LLAMA_API_KEY"] = "k", ["Path"] = "p" }));

        Assert.Equal("LLAMA_API_KEY=k\0Path=p\0windir=C:\\Windows\0\0", block);
    }

    [Fact]
    public void The_program_started_is_the_held_file_even_when_its_path_now_leads_to_another()
    {
        // The reviewer's probe3: the approved file is held through a junction, the junction is turned to another
        // folder, and the start at the same path ran the other program. Now the start is from the path Windows gives
        // for the held file, and the suspended process is checked to be that file.
        var approved = Copy("A", "cmd.exe");
        Copy("B", "whoami.exe");
        var junction = Path.Combine(_temp.Path, "J");
        Junction(junction, Path.Combine(_temp.Path, "A"));
        var program = Path.Combine(junction, "llama-server.exe");
        var held = ProgramFile.Hold(program);
        Directory.Delete(junction);
        Junction(junction, Path.Combine(_temp.Path, "B"));

        var server = ServerProcess.Launch(Plan(program), held, Clean(), _ => { });
        try
        {
            Assert.Equal(IdentityOfFile(approved), server.Approved);
            Assert.Equal(IdentityOfFile(approved), ProgramFile.ImageOf(server.Id));
            Assert.False(server.HasExited);
        }
        finally
        {
            server.Dispose();
            Directory.Delete(junction);
        }
    }

    [Fact]
    public void A_started_program_that_is_not_the_approved_file_is_ended_before_it_runs()
    {
        var approved = Copy("A", "cmd.exe");
        var other = Copy("B", "cmd.exe");
        using var job = ChildJob.TryCreate()!;

        var refused = Assert.Throws<InvalidOperationException>(() => ServerProcess.StartApproved(other, IdentityOfFile(approved), [], Clean(), job));

        Assert.Equal(ServerProcess.NotTheApprovedWords, refused.Message);
        Assert.Equal([], job.ProcessIds() ?? [-1]);
    }

    [Fact]
    public void The_approved_file_cannot_be_renamed_or_replaced_while_the_server_runs()
    {
        // The second look at C3, H2: a running program's file can be renamed, and another put in its place.
        var program = Copy("A", "cmd.exe");
        var server = ServerProcess.Launch(Plan(program), ProgramFile.Hold(program), Clean(), _ => { });
        try
        {
            Assert.ThrowsAny<IOException>(() => File.Move(program, program + ".old"));
            Assert.ThrowsAny<Exception>(() => File.WriteAllBytes(program, [1]));
            Assert.True(File.Exists(program));
        }
        finally
        {
            server.Dispose();
        }

        // Let go with the server.
        File.Move(program, program + ".old");
    }

    [Fact]
    public async Task A_process_of_the_job_that_hides_its_program_stops_the_server()
    {
        // The second look at C3, H5 (the reviewer's other-dacl): a process the job lists whose access list refuses
        // every asking was passed over as ended. Now the second check in a row that cannot ask it stops the server.
        var program = Copy("A", "cmd.exe");
        var violations = new List<WatchViolation>();
        var server = ServerProcess.Launch(Plan(program), ProgramFile.Hold(program), Clean(), violation => { lock (violations) { violations.Add(violation); } });
        try
        {
            var until = DateTime.UtcNow.AddSeconds(10);
            while (server.Watchdog!.Checks == 0 && DateTime.UtcNow < until)
            {
                await Task.Delay(100);
            }

            Assert.True(server.Watchdog.Checks > 0, "the watchdog's first check passed");
            EmptyAccessList(server.Id);
            if (ProgramFile.ImageOf(server.Id) is not null)
            {
                // An account that may read any process (an administrator with the debug right, as on the build
                // computer, 2026-11-30) still reads it: the case cannot be staged there, and no test depends on rights.
                Console.WriteLine("::warning title=axChat's hidden process::this account still reads a process that refuses its asking: the case was not run here.");
                return;
            }

            until = DateTime.UtcNow.AddSeconds(10);
            while (server.Watchdog.Violation is null && DateTime.UtcNow < until)
            {
                await Task.Delay(100);
            }

            Assert.Equal(new WatchViolation(WatchProblem.ProgramUnreadable, server.Id, 0, string.Empty), server.Watchdog.Violation);
            await server.Ended.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.True(server.HasExited);
            lock (violations)
            {
                Assert.Single(violations);
            }
        }
        finally
        {
            server.Dispose();
        }
    }

    private static void Junction(string link, string target)
    {
        using var mklink = Process.Start(new ProcessStartInfo(System32("cmd.exe"), $"/d /c mklink /J \"{link}\" \"{target}\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
        })!;
        mklink.StandardOutput.ReadToEnd();
        mklink.WaitForExit();
        Assert.True(Directory.Exists(link), "the junction was made");
    }

    /// <summary>The process's access list made empty, as the reviewer's helper did to itself: nobody may ask it anything.</summary>
    private static void EmptyAccessList(int id)
    {
        var process = OpenProcess(WriteDac, false, id);
        Assert.NotEqual(0, process);
        try
        {
            var acl = new byte[8];
            Assert.True(InitializeAcl(acl, acl.Length, 2));
            var pinned = GCHandle.Alloc(acl, GCHandleType.Pinned);
            try
            {
                Assert.Equal(0u, SetSecurityInfo(process, KernelObject, DaclInformation, 0, 0, pinned.AddrOfPinnedObject(), 0));
            }
            finally
            {
                pinned.Free();
            }
        }
        finally
        {
            CloseHandle(process);
        }
    }

    private const uint WriteDac = 0x00040000;
    private const int KernelObject = 6;
    private const int DaclInformation = 4;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint access, bool inherit, int id);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool InitializeAcl(byte[] acl, int length, int revision);

    [DllImport("advapi32.dll")]
    private static extern uint SetSecurityInfo(nint handle, int objectType, int information, nint owner, nint group, nint dacl, nint sacl);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
