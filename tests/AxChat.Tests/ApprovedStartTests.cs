using System.Diagnostics;
using System.Runtime.InteropServices;
using AxChat.Core;
using AxKit.Core;
using AxKit.TestShared;

namespace AxChat.Tests;

/// <summary>
/// The program started is the approved code, and stays it (SPEC.md CH-10.6; the second look at C3, H1, H2, H5; the
/// third, H-a to H-d, M-a, M-b and the Lows): the file's identity and the native name a process was created from
/// (<see cref="ProgramFile"/>); the program and every library of its folder held and hashed (<see cref="HeldProgram"/>);
/// the server started suspended in its job from the held program's native path, checked, then let run
/// (<see cref="ServerProcess.StartApproved"/>), the reviewer's junction swap (probe3) among them; the reviewer's
/// scenario B (a foreign program whose path is turned into a link to the approved file) and a program in a stream of the
/// approved file, which have the approved file's identity and another name; a process of the job that hides its
/// program. The programs are copies of Windows' own: cmd.exe, which waits on its console whatever it is given, and
/// whoami.exe, which ends at once; the libraries are files of a few bytes; no server, nothing on the network.
/// </summary>
public sealed class ApprovedStartTests : IDisposable
{
    private readonly TempFolder _temp = new("axChat-start");

    public void Dispose() => _temp.Dispose();

    private static string System32(string name) => Path.Combine(Environment.SystemDirectory, name);

    private static Dictionary<string, string> Clean() =>
        LlamaServer.Environment(Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Select(entry => new KeyValuePair<string, string?>((string)entry.Key, entry.Value as string)), "fixture-key-not-secret");

    /// <summary>A copy of a program of Windows' as llama-server.exe in a folder of its own, with two libraries beside it.</summary>
    private string Copy(string folder, string program)
    {
        var path = Path.Combine(_temp.Path, folder, "llama-server.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.Copy(System32(program), path);
        File.WriteAllText(Path.Combine(_temp.Path, folder, "llama.dll"), "llama");
        File.WriteAllText(Path.Combine(_temp.Path, folder, "ggml-base.dll"), "ggml");
        return path;
    }

    private LaunchPlan Plan(string program) => new(program, 50124, _temp.Path, Path.Combine(_temp.Path, "none.ini"), 1, Path.Combine(_temp.Path, "none-key.pem"), Path.Combine(_temp.Path, "none-certificate.pem"));

    private static FileIdentity IdentityOfFile(string path)
    {
        using var file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return ProgramFile.IdentityOf(file)!;
    }

    private static string NtPathOfFile(string path)
    {
        using var file = File.OpenHandle(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return ProgramFile.NtPath(file)!;
    }

    // ---- the file and the image ----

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
    public void The_image_of_a_process_is_the_native_name_it_was_created_from()
    {
        var image = ProgramFile.ImageOf(Environment.ProcessId);

        Assert.Equal(ImageState.Named, image.State);
        Assert.StartsWith(@"\Device\", image.Name, StringComparison.Ordinal);
        Assert.True(ProgramFile.IsSameImage(image.Name, NtPathOfFile(Environment.ProcessPath!)));
        Assert.Equal(IdentityOfFile(Environment.ProcessPath!), ProgramFile.IdentityOfImage(image.Name));
        // H-c: an id Windows knows no process of is an ended process (error 87), never an unreadable one.
        Assert.Equal(ProcessImage.Ended, ProgramFile.ImageOf(-4));
    }

    [Fact]
    public void A_process_that_has_ended_is_said_ended_by_its_handle()
    {
        using var process = Process.Start(new ProcessStartInfo(System32("whoami.exe")) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true })!;
        process.StandardOutput.ReadToEnd();
        Assert.True(process.WaitForExit(10_000));

        // The handle is held, so the id is still the process's: its handle is signalled.
        Assert.Equal(ProcessImage.Ended, ProgramFile.ImageOf(process.Handle));
        Assert.Equal(ProcessImage.Ended, ProgramFile.ImageOf(process.Id));
    }

    [Theory]
    [InlineData(@"\Device\HarddiskVolume3\llama\llama-server.exe", true)]
    [InlineData(@"\DEVICE\HARDDISKVOLUME3\LLAMA\LLAMA-SERVER.EXE", true)]
    [InlineData(@"\Device\HarddiskVolume3\llama\llama-server.exe:x", false)]
    [InlineData(@"\Device\HarddiskVolume3\llama\llama-server.exe::$DATA", false)]
    [InlineData(@"\Device\HarddiskVolume3\other\llama-server.exe", false)]
    [InlineData(@"\Device\HarddiskVolume4\llama\llama-server.exe", false)]
    [InlineData("", false)]
    public void A_process_runs_the_approved_program_only_by_its_very_name(string image, bool same) =>
        Assert.Equal(same, ProgramFile.IsSameImage(image, @"\Device\HarddiskVolume3\llama\llama-server.exe"));

    [Fact]
    public void The_server_is_started_from_its_native_path_under_Windows_global_root_in_its_own_folder()
    {
        // M-b: no drive letter of this session; the working folder the program's own (the second look at C2, H1).
        var start = ProgramFile.StartPath(@"\Device\HarddiskVolume3\llama\llama-server.exe");

        Assert.Equal(@"\\.\GLOBALROOT\Device\HarddiskVolume3\llama\llama-server.exe", start);
        Assert.Equal(@"\\.\GLOBALROOT\Device\HarddiskVolume3\llama", ProgramFile.StartFolder(start));
    }

    [Fact]
    public void The_environment_goes_to_Windows_sorted_and_ended_by_two_nulls()
    {
        var block = new string(ServerProcess.EnvironmentBlock(new Dictionary<string, string> { ["windir"] = @"C:\Windows", ["LLAMA_API_KEY"] = "k", ["Path"] = "p" }));

        Assert.Equal("LLAMA_API_KEY=k\0Path=p\0windir=C:\\Windows\0\0", block);
    }

    // ---- the code held ----

    [Fact]
    public void The_program_and_every_library_of_its_folder_are_held_and_hashed()
    {
        var program = Copy("A", "whoami.exe");
        File.WriteAllText(Path.Combine(_temp.Path, "A", "notes.txt"), "not a library");

        using var held = HeldProgram.Hold(program);

        Assert.Equal(["llama-server.exe", "ggml-base.dll", "llama.dll"], held.Files.Select(file => file.Name));
        Assert.Equal(ProgramApproval.Of(new MemoryStream("llama"u8.ToArray())), held.Files[2].Sha256);
        Assert.Equal(NtPathOfFile(program), held.NtPath);
        Assert.Equal(IdentityOfFile(program), held.Identity);
        Assert.True(held.Libraries.SetEquals(["GGML-BASE.DLL", "llama.dll"]));
    }

    [Fact]
    public void A_library_changed_added_or_removed_asks_again()
    {
        // H-d: b12810's llama-server.exe is a launcher of 10 KB; its code is in the libraries beside it.
        var program = Copy("A", "whoami.exe");
        var folder = Path.Combine(_temp.Path, "A");
        IReadOnlyList<ServerFile> approved;
        using (var held = HeldProgram.Hold(program))
        {
            approved = held.Files;
        }

        File.WriteAllText(Path.Combine(folder, "llama.dll"), "changed");
        var changed = Files(program);
        Assert.Equal(ApprovalState.Changed, ProgramApproval.State(approved, changed));
        Assert.Equal("llama.dll changed", ProgramApproval.ChangeWords(approved, changed));

        File.WriteAllText(Path.Combine(folder, "llama.dll"), "llama");
        Assert.Equal(ApprovalState.Approved, ProgramApproval.State(approved, Files(program)));

        File.WriteAllText(Path.Combine(folder, "ggml-cpu-evil.dll"), "added");
        var added = Files(program);
        Assert.Equal(ApprovalState.Changed, ProgramApproval.State(approved, added));
        Assert.Equal("ggml-cpu-evil.dll added", ProgramApproval.ChangeWords(approved, added));

        File.Delete(Path.Combine(folder, "ggml-cpu-evil.dll"));
        File.Delete(Path.Combine(folder, "ggml-base.dll"));
        var removed = Files(program);
        Assert.Equal(ApprovalState.Changed, ProgramApproval.State(approved, removed));
        Assert.Equal("ggml-base.dll removed", ProgramApproval.ChangeWords(approved, removed));
    }

    private static IReadOnlyList<ServerFile> Files(string program)
    {
        using var held = HeldProgram.Hold(program);
        return held.Files;
    }

    [Fact]
    public void A_library_cannot_be_written_renamed_replaced_or_removed_while_the_server_runs()
    {
        var program = Copy("A", "cmd.exe");
        var library = Path.Combine(_temp.Path, "A", "llama.dll");
        var server = ServerProcess.Launch(Plan(program), HeldProgram.Hold(program), Clean(), _ => { });
        try
        {
            Assert.ThrowsAny<Exception>(() => File.WriteAllText(library, "replaced"));
            Assert.ThrowsAny<IOException>(() => File.Move(library, library + ".old"));
            Assert.ThrowsAny<Exception>(() => File.Delete(library));
            File.WriteAllText(library + ".new", "new");
            Assert.ThrowsAny<IOException>(() => File.Replace(library + ".new", library, null));
            Assert.ThrowsAny<IOException>(() => File.Move(program, program + ".old"));
            // Nor the folder, whose path the server's processes load their libraries from.
            Assert.ThrowsAny<IOException>(() => Directory.Move(Path.Combine(_temp.Path, "A"), Path.Combine(_temp.Path, "A2")));
            Assert.Equal("llama", File.ReadAllText(library));
        }
        finally
        {
            server.Dispose();
        }

        // Let go with the server.
        File.Move(library, library + ".old");
    }

    [Fact]
    public void A_library_added_after_the_hash_ends_the_start_before_it_runs()
    {
        var program = Copy("A", "cmd.exe");
        var held = HeldProgram.Hold(program);
        try
        {
            File.WriteAllText(Path.Combine(_temp.Path, "A", "ggml-cpu-late.dll"), "late");

            var refused = Assert.Throws<InvalidOperationException>(() => ServerProcess.Launch(Plan(program), held, Clean(), _ => { }));

            Assert.Equal(ServerProcess.LibrariesChangedWords, refused.Message);
        }
        finally
        {
            held.Dispose();
        }
    }

    [Fact]
    public void A_library_that_links_to_a_file_elsewhere_is_refused()
    {
        var program = Copy("A", "whoami.exe");
        var elsewhere = Path.Combine(_temp.Path, "elsewhere.dll");
        File.WriteAllText(elsewhere, "elsewhere");
        if (!CreateSymbolicLinkW(Path.Combine(_temp.Path, "A", "ggml-cpu-x64.dll"), elsewhere, AllowUnprivileged))
        {
            // An account that may not make links (no developer mode): the case cannot be staged here.
            Console.WriteLine("::warning title=axChat's linked library::this account may not make a symbolic link: the case was not run here.");
            return;
        }

        var refused = Assert.Throws<InvalidOperationException>(() => HeldProgram.Hold(program));

        Assert.Equal(HeldProgram.NotInFolderWords, refused.Message);
        // Nothing stays held: the program can be renamed.
        File.Move(program, program + ".old");
    }

    // ---- the start ----

    [Fact]
    public void The_program_started_is_the_held_file_even_when_its_path_now_leads_to_another()
    {
        // The reviewer's probe3: the approved file is held through a junction, the junction is turned to another
        // folder, and the start at the same path ran the other program. Now the start is from the held file's native
        // path, and the suspended process is checked to be that file.
        var approved = Copy("A", "cmd.exe");
        Copy("B", "whoami.exe");
        var junction = Path.Combine(_temp.Path, "J");
        Junction(junction, Path.Combine(_temp.Path, "A"));
        var program = Path.Combine(junction, "llama-server.exe");
        var held = HeldProgram.Hold(program);
        Directory.Delete(junction);
        Junction(junction, Path.Combine(_temp.Path, "B"));

        var server = ServerProcess.Launch(Plan(program), held, Clean(), _ => { });
        try
        {
            Assert.Equal(NtPathOfFile(approved), server.ApprovedImage);
            Assert.True(ProgramFile.IsSameImage(ProgramFile.ImageOf(server.Id).Name, NtPathOfFile(approved)));
            Assert.False(server.HasExited);
            // M-a: in its job from its creation.
            Assert.Contains(server.Id, server.ProcessIds() ?? []);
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
        using var held = HeldProgram.Hold(approved);
        using var job = ChildJob.TryCreate()!;

        var refused = Assert.Throws<InvalidOperationException>(() => ServerProcess.StartApproved(ProgramFile.StartPath(NtPathOfFile(other)), held, [], Clean(), job));

        Assert.Equal(ServerProcess.NotTheApprovedWords, refused.Message);
        // The ended process leaves the job's list a moment after it has ended (seen on a loaded run and on the build
        // computer, 2026-12-01): wait a bounded time for the list to empty, never take its first reading.
        var ids = job.ProcessIds() ?? [-1];
        var until = DateTime.UtcNow.AddSeconds(5);
        while (ids.Count > 0 && DateTime.UtcNow < until)
        {
            Thread.Sleep(50);
            ids = job.ProcessIds() ?? [-1];
        }

        Assert.Equal([], ids);
    }

    [Fact]
    public void Each_refusal_before_the_run_has_its_own_true_words()
    {
        // H-c and the Lows: an image Windows will not name is no identity, never "not the approved"; an ended one ended
        // from outside; a process outside its job its own words (M-a); a library added since the hash (H-d).
        var program = Copy("A", "whoami.exe");
        using var held = HeldProgram.Hold(program);
        var named = new ProcessImage(ImageState.Named, held.NtPath);
        IReadOnlyList<string> libraries = ["ggml-base.dll", "llama.dll"];

        Assert.Null(ServerProcess.Refusal(named, held, true, libraries));
        Assert.Equal(ServerProcess.EndedBeforeRunWords, ServerProcess.Refusal(ProcessImage.Ended, held, true, libraries));
        Assert.Equal(ServerProcess.NoIdentityWords, ServerProcess.Refusal(ProcessImage.Unreadable, held, true, libraries));
        Assert.Equal(ServerProcess.NotTheApprovedWords, ServerProcess.Refusal(named with { Name = held.NtPath + ":evil" }, held, true, libraries));
        Assert.Equal(ServerProcess.NotInJobWords, ServerProcess.Refusal(named, held, false, libraries));
        Assert.Equal(ServerProcess.LibrariesChangedWords, ServerProcess.Refusal(named, held, true, [.. libraries, "ggml-cpu-late.dll"]));
        // The last look at C3c, L1: a folder that cannot be read has words of its own, not a library added.
        Assert.Equal(ServerProcess.FolderUnreadableWords, ServerProcess.Refusal(named, held, true, null));
        Assert.All(new[] { ServerProcess.EndedBeforeRunWords, ServerProcess.NoIdentityWords, ServerProcess.NotTheApprovedWords, ServerProcess.NotInJobWords, ServerProcess.LibrariesChangedWords, ServerProcess.FolderUnreadableWords },
            words => Assert.Contains(words, ServerProcess.RefusalWords));
    }

    /// <summary>A copy of a program with one library name of its imports changed, a letter for a letter, so that Windows' loader does not find it.</summary>
    private static void RenameImport(string program, string library, string missing)
    {
        var bytes = File.ReadAllBytes(program);
        var from = System.Text.Encoding.ASCII.GetBytes(library);
        var to = System.Text.Encoding.ASCII.GetBytes(missing);
        var found = 0;
        for (var at = 0; at + from.Length <= bytes.Length; at++)
        {
            if (bytes.AsSpan(at, from.Length).SequenceEqual(from))
            {
                to.CopyTo(bytes, at);
                found++;
            }
        }

        Assert.True(found > 0);
        File.WriteAllBytes(program, bytes);
    }

    [Fact]
    public async Task A_library_the_program_does_not_find_is_said_as_that_with_no_window_of_windows()
    {
        // The last look at C3c, L2: the probe's start left Windows' System Error windows open and waited out the help's
        // time; the start fails critical errors now, and the code 0xC0000135 has words of its own.
        var program = Copy("A", "whoami.exe");
        RenameImport(program, "VERSION.dll", "VERSIOQ.dll");
        using var held = HeldProgram.Hold(program);

        var (help, problem) = await ServerProcess.HelpAsync(held, LlamaServer.CleanEnvironment(Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Select(entry => new KeyValuePair<string, string?>((string)entry.Key, entry.Value as string))), CancellationToken.None);

        Assert.Null(help);
        Assert.Equal(ServerProcess.LibraryNotFoundWords, problem);
        Assert.Equal(ServerProcess.LibraryNotFoundWords, ServerProcess.EndWords(ServerProcess.LibraryNotFoundCode));
        Assert.Equal("code 1", ServerProcess.EndWords(1));
    }

    [Fact]
    public async Task A_library_named_as_one_of_windows_in_the_programs_folder_is_not_the_one_loaded()
    {
        // The last look at C3c, M2: a library in the folder named as one of Windows' own that the program imports is
        // passed over: the loader takes System32's first. Staged with another of Windows' libraries under that name,
        // which lacks the functions the program asks for: loaded, it would end the program with 0xC0000139.
        var program = Copy("A", "whoami.exe");
        foreach (var file in Directory.GetFiles(Path.GetDirectoryName(program)!, "*.dll"))
        {
            File.Delete(file);
        }

        File.Copy(System32("netutils.dll"), Path.Combine(Path.GetDirectoryName(program)!, "VERSION.dll"));
        using var held = HeldProgram.Hold(program);
        using var job = ChildJob.TryCreate()!;

        using var process = ServerProcess.StartApproved(held.StartPath, held, ["/?"], Clean(), job);
        await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(15));

        Assert.Equal(0, process.ExitCode);
    }

    [Fact]
    public void A_library_built_for_another_processor_is_refused()
    {
        // The last look at C3c, L3: a native library of another machine than the program's is no part of its build.
        var program = Copy("A", "whoami.exe");
        var x86 = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SystemX86), "version.dll");
        File.Copy(x86, Path.Combine(Path.GetDirectoryName(program)!, "version.dll"));

        var refused = Assert.Throws<InvalidOperationException>(() => HeldProgram.Hold(program));
        Assert.Equal(HeldProgram.OtherMachineWords, refused.Message);
        Assert.True(HeldProgram.IsRefusal(refused.Message));

        // One of the program's own machine is taken, and a .NET assembly, which the loader never loads as a native library, whatever its machine.
        File.Delete(Path.Combine(Path.GetDirectoryName(program)!, "version.dll"));
        File.Copy(System32("version.dll"), Path.Combine(Path.GetDirectoryName(program)!, "version.dll"));
        File.Copy(typeof(HeldProgram).Assembly.Location, Path.Combine(Path.GetDirectoryName(program)!, "AxChat.Core.dll"));
        using var held = HeldProgram.Hold(program);
        Assert.Contains("version.dll", held.Libraries);
    }

    [Fact]
    public async Task The_help_is_read_through_a_pipe_from_the_approved_program_in_a_job_of_its_own()
    {
        // M-a, M-b: the help's start is the server's start, its output through a pipe it alone inherits. whoami.exe
        // takes no --help; a copy away from its message file prints a space where its words would be.
        var program = Copy("A", "whoami.exe");
        using var held = HeldProgram.Hold(program);

        var (help, problem) = await ServerProcess.HelpAsync(held, LlamaServer.CleanEnvironment(Environment.GetEnvironmentVariables().Cast<System.Collections.DictionaryEntry>()
            .Select(entry => new KeyValuePair<string, string?>((string)entry.Key, entry.Value as string))), CancellationToken.None);

        Assert.Null(problem);
        Assert.NotNull(help);
        Assert.NotEmpty(help);
    }

    // ---- the watchdog's view of the programs ----

    [Fact]
    public void A_foreign_program_whose_path_is_turned_into_a_link_to_the_approved_file_is_another_program()
    {
        // The reviewer's scenario B: a program started from B\llama-server.exe, whose path is then renamed and made a
        // hard link to the approved file. Reopening the image's path gave the approved file's identity, and the
        // watchdog passed it (c3b-review probe-run1.txt, "B swap ... CheckPrograms violation: none"); its name at
        // creation is B's.
        var approved = Copy("A", "cmd.exe");
        var foreign = Copy("B", "cmd.exe");
        using var held = HeldProgram.Hold(approved);
        using var process = Process.Start(new ProcessStartInfo(foreign, "/d /k") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true })!;
        try
        {
            File.Move(foreign, foreign + ".old");
            Assert.True(CreateHardLinkW(foreign, approved, 0));
            var image = ProgramFile.ImageOf(process.Id);

            // What the old check compared now matches; the name does not.
            Assert.Equal(held.Identity, ProgramFile.IdentityOfImage(image.Name));
            Assert.Equal(new WatchViolation(WatchProblem.OtherProgram, process.Id, 0, string.Empty), ServerWatch.CheckPrograms(new Dictionary<int, ProcessImage> { [process.Id] = image }, held.NtPath, null));
        }
        finally
        {
            process.Kill();
            process.WaitForExit(10_000);
        }
    }

    [Fact]
    public void A_program_in_a_stream_of_the_approved_file_is_another_program()
    {
        // The reviewer's scenario A: a program written into a stream of the held approved file (a stream has its own
        // sharing) has the file's identity, and the watchdog passed it (probe-run1.txt, "A stream ... violation: none").
        var approved = Copy("A", "cmd.exe");
        using var held = HeldProgram.Hold(approved);
        using (var stream = new FileStream(approved + ":evil", FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(File.ReadAllBytes(System32("cmd.exe")));
        }

        using var process = Process.Start(new ProcessStartInfo(approved + ":evil", "/d /k") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true })!;
        try
        {
            var image = ProgramFile.ImageOf(process.Id);

            Assert.Contains(':', image.Name);
            Assert.Equal(held.Identity, ProgramFile.IdentityOfImage(image.Name.Split(':')[0]));
            Assert.Equal(WatchProblem.OtherProgram, ServerWatch.CheckPrograms(new Dictionary<int, ProcessImage> { [process.Id] = image }, held.NtPath, null)?.Problem);
        }
        finally
        {
            process.Kill();
            process.WaitForExit(10_000);
        }
    }

    [Fact]
    public async Task A_library_added_while_the_server_runs_stops_it()
    {
        // H-d: a file added cannot be held off; the watchdog sees it at its next check.
        var program = Copy("A", "cmd.exe");
        var violations = new List<WatchViolation>();
        var server = ServerProcess.Launch(Plan(program), HeldProgram.Hold(program), Clean(), violation => { lock (violations) { violations.Add(violation); } });
        try
        {
            await Until(() => server.Watchdog!.Checks > 0);
            File.WriteAllText(Path.Combine(_temp.Path, "A", "ggml-cpu-added.dll"), "added");
            await Until(() => server.Watchdog!.Violation is not null);

            Assert.Equal(new WatchViolation(WatchProblem.LibraryAdded, 0, 0, string.Empty) { File = "ggml-cpu-added.dll" }, server.Watchdog!.Violation);
            Assert.Equal("a library, ggml-cpu-added.dll, was added to the folder of the llama-server you approved, where its processes could load it", server.Watchdog.Violation!.Words);
            await server.Ended.WaitAsync(TimeSpan.FromSeconds(10));
        }
        finally
        {
            server.Dispose();
        }
    }

    [Fact]
    public async Task A_process_of_the_job_that_hides_its_program_stops_the_server_at_once()
    {
        // The second look at C3, H5 (the reviewer's other-dacl): a process the job lists whose access list refuses
        // every asking was passed over as ended; then after one check's grace, which a chain of such processes, each a
        // new id, never left (H-c). Now the first check that cannot ask it stops the server.
        var program = Copy("A", "cmd.exe");
        var violations = new List<WatchViolation>();
        var server = ServerProcess.Launch(Plan(program), HeldProgram.Hold(program), Clean(), violation => { lock (violations) { violations.Add(violation); } });
        try
        {
            await Until(() => server.Watchdog!.Checks > 0);
            Assert.True(server.Watchdog!.Checks > 0, "the watchdog's first check passed");
            EmptyAccessList(server.Id);
            if (ProgramFile.ImageOf(server.Id).State != ImageState.Unreadable)
            {
                // An account that may read any process (an administrator with the debug right, as on the build
                // computer, 2026-11-30) still reads it: the case cannot be staged there, and no test depends on rights.
                Console.WriteLine("::warning title=axChat's hidden process::this account still reads a process that refuses its asking: the case was not run here.");
                return;
            }

            await Until(() => server.Watchdog.Violation is not null);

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

    private static async Task Until(Func<bool> condition)
    {
        var until = DateTime.UtcNow.AddSeconds(10);
        while (!condition() && DateTime.UtcNow < until)
        {
            await Task.Delay(100);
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
    private const int AllowUnprivileged = 2;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint access, bool inherit, int id);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool InitializeAcl(byte[] acl, int length, int revision);

    [DllImport("advapi32.dll")]
    private static extern uint SetSecurityInfo(nint handle, int objectType, int information, nint owner, nint group, nint dacl, nint sacl);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CreateHardLinkW(string link, string existing, nint reserved);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.I1)]
    private static extern bool CreateSymbolicLinkW(string link, string target, int flags);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(nint handle);
}
