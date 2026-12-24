using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using System.Text;
using System.Text.RegularExpressions;
using AxKit.Core;

namespace AxKit.Tests;

/// <summary>
/// The pipes of axKit's own (security rule SR-30): a pipe is connected to only when this user owns it and it is
/// not below Medium integrity, a line is read whole up to its cap and refused past it, within its time where one is
/// given, and every client of an axKit pipe connects through the one place.
/// </summary>
[Trait("Holds", "tools-door")]
public sealed class UserPipeTests
{
    /// <summary>
    /// The wait for a pipe's connection or read that only a hang reaches; alone either takes milliseconds. The end of
    /// each comes back through the thread pool (the pipes are made asynchronous, as axKit's are), and beside every other
    /// test class, with builders' test runs on the computer, the pool once took more than five seconds (2026-12-02,
    /// 2026-12-21, 2026-12-23) and once more than thirty, when the read was itself a work item of the pool's queued
    /// behind every other (2026-12-23). So no read here waits in that queue: a pipe's byte is asked at once
    /// (<see cref="NextByte"/>) and a line on a thread of its own. No limit under test is one of these.
    /// </summary>
    private static readonly TimeSpan Hang = TimeSpan.FromMinutes(2);

    /// <summary>The next byte of <paramref name="pipe"/>, -1 at its end: the read is asked of Windows before this returns, so a write to an unbuffered pipe after it is taken.</summary>
    private static async Task<int> NextByte(PipeStream pipe)
    {
        var one = new byte[1];
        return await pipe.ReadAsync(one).AsTask().WaitAsync(Hang) == 0 ? -1 : one[0];
    }

    [Fact]
    public void A_line_is_read_whole_and_a_longer_one_refused()
    {
        using var reader = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes("hello\r\n" + new string('x', 70_000) + "\nafter\n")));
        Assert.Equal("hello", UserPipe.ReadLine(reader));
        Assert.Null(UserPipe.ReadLine(reader));
    }

    [Fact]
    public void The_last_line_without_an_end_comes_back_and_then_nothing()
    {
        using var reader = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes("one")));
        Assert.Equal("one", UserPipe.ReadLine(reader));
        Assert.Null(UserPipe.ReadLine(reader));
    }

    [Fact]
    public void A_line_is_held_to_the_cap_its_reader_gives()
    {
        // A window's answer to the broker has a cap of its own: a line of exactly the cap is read, one longer ends the exchange.
        using var within = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(new string('x', 100) + "\n")));
        Assert.Equal(100, UserPipe.ReadLine(within, 100)?.Length);
        using var past = new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(new string('x', 101) + "\n")));
        Assert.Null(UserPipe.ReadLine(past, 100));
    }

    /// <summary>
    /// A pipe of the right name is used only when this user owns it. The owner compared is a seam, since a pipe
    /// of another Windows account cannot be staged in a test: the window's own pipe, made as every axKit pipe is, is
    /// given when this user is asked for and is not given, with nothing written to it, when another identity is.
    /// </summary>
    [Theory]
    [InlineData(PipeDirection.InOut, PipeDirection.InOut)]
    [InlineData(PipeDirection.In, PipeDirection.Out)]
    public async Task A_pipe_is_given_only_when_the_owner_asked_for_owns_it(PipeDirection served, PipeDirection connected)
    {
        var name = "AxKit-test-" + Guid.NewGuid().ToString("N");
        using var server = NamedPipeServerStreamAcl.Create(name, served, 2, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, UserPipe.Security());

        var first = server.WaitForConnectionAsync();
        using (var own = UserPipe.Connect(name, connected, 2000))
        {
            Assert.NotNull(own);
            await first.WaitAsync(Hang);
            // The read first: a pipe made without a buffer, as axKit's are, holds a write until it is read.
            var read = NextByte(server);
            own.WriteByte(7);
            Assert.Equal(7, await read);
        }

        server.Disconnect();
        var second = server.WaitForConnectionAsync();
        var other = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
        Assert.NotEqual(other, UserPipe.User());
        Assert.Null(UserPipe.Connect(name, connected, 2000, other));
        // The connection was made and let go: nothing of a request reached the pipe.
        await second.WaitAsync(Hang);
        Assert.Equal(-1, await NextByte(server));
    }

    /// <summary>
    /// A process of this same user at Low integrity (sandboxed, and no AppContainer) can make a pipe under a free axKit
    /// name, and Windows makes this user its owner, so the owner alone would let it in. Staged so: the pipe made while
    /// this thread impersonates a copy of the process's own token set to Low. It is not given, and nothing reaches it.
    /// </summary>
    [Theory]
    [InlineData(PipeDirection.InOut, PipeDirection.InOut)]
    [InlineData(PipeDirection.In, PipeDirection.Out)]
    public async Task A_pipe_a_Low_integrity_process_of_this_user_made_is_not_given(PipeDirection served, PipeDirection connected)
    {
        var name = "AxKit-test-" + Guid.NewGuid().ToString("N");
        using var low = LowToken();
        using var squat = WindowsIdentity.RunImpersonated(low, () => new NamedPipeServerStream(name, served, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous));
        Assert.Equal(UserPipe.LowIntegrity, UserPipe.IntegrityOf(squat));

        var waited = squat.WaitForConnectionAsync();
        Assert.Null(UserPipe.Connect(name, connected, 2000));
        await waited.WaitAsync(Hang);
        Assert.Equal(-1, await NextByte(squat));
    }

    /// <summary>
    /// The integrity label's seam, beside the owner's: a label below Medium is refused, Medium and above are given. A
    /// pipe without a label entry, as every pipe a Medium or High process of this user makes is, reads as Medium.
    /// </summary>
    [Theory]
    [InlineData(0x0000, false)]
    [InlineData(0x1000, false)]
    [InlineData(0x1FFF, false)]
    [InlineData(0x2000, true)]
    [InlineData(0x2100, true)]
    [InlineData(0x3000, true)]
    [InlineData(0x4000, true)]
    public void A_pipe_is_given_only_at_Medium_integrity_or_above(int integrity, bool given)
    {
        Assert.Equal(given, UserPipe.Trusted(integrity));
    }

    [Fact]
    public void A_pipe_of_this_process_reads_as_Medium_or_above()
    {
        var name = "AxKit-test-" + Guid.NewGuid().ToString("N");
        using var server = NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, UserPipe.Security());
        Assert.True(UserPipe.IntegrityOf(server) >= UserPipe.MediumIntegrity);
    }

    /// <summary>
    /// A client that connects and sends nothing holds a window's single instance only until the read's time is up; the
    /// instance is then let go of its client and serves the next one, its name never free.
    /// </summary>
    [Fact]
    public async Task A_line_not_sent_in_time_ends_the_read_and_the_instance_serves_the_next_client()
    {
        var name = "AxKit-test-" + Guid.NewGuid().ToString("N");
        using var server = NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, UserPipe.Security());
        var first = server.WaitForConnectionAsync();
        using var silent = UserPipe.Connect(name, PipeDirection.InOut, 2000);
        Assert.NotNull(silent);
        await first.WaitAsync(Hang);
        // The limit under test: 200 milliseconds, after which a silent line ends the read.
        using (var reader = new StreamReader(server, new UTF8Encoding(false), false, 1024, leaveOpen: true))
        using (var limit = new CancellationTokenSource(200))
        {
            Assert.ThrowsAny<OperationCanceledException>(() => UserPipe.ReadLine(reader, limit.Token));
        }

        server.Disconnect();
        var second = server.WaitForConnectionAsync();
        using var next = UserPipe.Connect(name, PipeDirection.InOut, 2000);
        Assert.NotNull(next);
        await second.WaitAsync(Hang);
        // The next client's line on a thread of its own, not one of the pool's queue.
        var read = Task.Factory.StartNew(
            () =>
            {
                using var reader = new StreamReader(server, new UTF8Encoding(false), false, 1024, leaveOpen: true);
                using var limit = new CancellationTokenSource(Hang);
                return UserPipe.ReadLine(reader, limit.Token);
            },
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default);
        next.Write(Encoding.UTF8.GetBytes("state\n"));
        Assert.Equal("state", await read.WaitAsync(Hang));
    }

    [Fact]
    public void A_pipe_that_is_not_there_is_no_pipe_in_time()
    {
        Assert.Throws<TimeoutException>(() => UserPipe.Connect("AxKit-test-" + Guid.NewGuid().ToString("N"), PipeDirection.InOut, 50));
    }

    /// <summary>
    /// No file of <c>src</c> makes a pipe's client end itself, so that no client passes by the owner's check. Every
    /// client is <see cref="UserPipe.Connect(string, PipeDirection, int)"/>, which asks the owner and the label, the
    /// test runner's too.
    /// </summary>
    [Fact]
    public void Every_client_of_a_pipe_connects_through_the_one_place()
    {
        var root = SourceTexts.RepositoryRoot();
        var allowed = new[] { "src/AxKit.Core/UserPipe.cs" };
        var offenders = new List<string>();
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal) || allowed.Contains(relative))
            {
                continue;
            }

            if (Regex.IsMatch(File.ReadAllText(file), @"new\s+NamedPipeClientStream\s*\("))
            {
                offenders.Add(relative);
            }
        }

        Assert.True(offenders.Count == 0, "A pipe is connected to outside UserPipe.Connect, which gives it only when this user owns it: " + string.Join("; ", offenders));
    }

    private const string PipeRule = "Security rule SR-30: Every pipe of axKit's is open to this Windows account alone, never the network";

    /// <summary>
    /// The access list every axKit pipe is made with, read on a pipe made with it: owned by this account, the network
    /// denied all of it, this account allowed to read, write and make instances, and no one else allowed anything.
    /// </summary>
    [Fact]
    public void A_pipe_is_open_to_this_account_alone_and_denied_to_the_network()
    {
        var user = UserPipe.User();
        var network = new SecurityIdentifier(WellKnownSidType.NetworkSid, null);
        var name = "AxKit-test-" + Guid.NewGuid().ToString("N");
        using var server = NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, UserPipe.Security());

        var security = server.GetAccessControl();
        var rules = security.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<System.IO.Pipes.PipeAccessRule>().ToList();
        Assert.True(security.GetOwner(typeof(SecurityIdentifier)) is SecurityIdentifier owner && owner == user, PipeRule + ": the pipe is not this account's.");
        // Synchronize is Windows' own part of a rule's rights, added to an allow and kept out of a deny by .NET itself.
        Assert.True(rules.Any(rule => rule.IdentityReference == network && rule.AccessControlType == System.Security.AccessControl.AccessControlType.Deny && (rule.PipeAccessRights | PipeAccessRights.Synchronize) == PipeAccessRights.FullControl),
            PipeRule + ": the network is not denied the pipe.");
        var allowed = rules.Where(rule => rule.AccessControlType == System.Security.AccessControl.AccessControlType.Allow).ToList();
        Assert.True(allowed.Count == 1 && allowed[0].IdentityReference == user && (allowed[0].PipeAccessRights & ~PipeAccessRights.Synchronize) == (PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance),
            PipeRule + ": someone besides this account is allowed the pipe, or the account more than reading, writing and new instances.");
    }

    /// <summary>The pipes a file of src serves that are not made with <see cref="UserPipe.Security"/>, as "file:line".</summary>
    private static List<string> ServedWithoutTheList(IEnumerable<(string File, string[] Lines)> sources)
    {
        var found = new List<string>();
        foreach (var (file, lines) in sources)
        {
            for (var i = 0; i < lines.Length; i++)
            {
                var code = WriteSites.CodeOf(lines[i]);
                if (Regex.IsMatch(code, @"NamedPipeServerStreamAcl\.Create\(|new\s+NamedPipeServerStream\s*\(") && !code.Contains("UserPipe.Security()", StringComparison.Ordinal))
                {
                    found.Add($"{file}:{i + 1}");
                }
            }
        }

        return found;
    }

    /// <summary>
    /// Every pipe src serves is made with the one access list, and the one client end connects at the Identification
    /// level, so that the window serving it may learn who connected and may not act as them; a planted server without
    /// the list is found.
    /// </summary>
    [Fact]
    public void Every_pipe_is_served_with_the_one_access_list_and_connected_to_at_identification()
    {
        var root = SourceTexts.RepositoryRoot();
        var sources = WriteSites.Sources(root).ToList();
        var found = ServedWithoutTheList(sources);
        Assert.True(found.Count == 0, PipeRule + ": a pipe is served without UserPipe.Security(): " + string.Join("; ", found));
        Assert.True(sources.Sum(source => source.Lines.Count(line => WriteSites.CodeOf(line).Contains("UserPipe.Security()", StringComparison.Ordinal))) >= 2, PipeRule + ": the pipes served were not found.");

        var client = SourceTexts.Member("src/AxKit.Core/UserPipe.cs", "public static NamedPipeClientStream? Connect(string name, PipeDirection direction, int timeoutMs, SecurityIdentifier owner)", bodyOnly: true);
        Assert.True(client.Contains("new NamedPipeClientStream(\".\", name, direction, PipeOptions.None, TokenImpersonationLevel.Identification);", StringComparison.Ordinal),
            PipeRule + ": the client end does not connect on this computer at the Identification level.");

        string[] planted =
        [
            "        pipe ??= NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, UserPipe.Security());",
            "        pipe ??= NamedPipeServerStreamAcl.Create(name, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.None, 0, 0, null);",
            "        using var open = new NamedPipeServerStream(name, PipeDirection.InOut);",
            "        // new NamedPipeServerStream(name) in a comment is none",
        ];
        Assert.Equal(["src/Planted.cs:2", "src/Planted.cs:3"], ServedWithoutTheList([("src/Planted.cs", planted)]));
    }

    /// <summary>A copy of this process's token, its integrity set to Low, to impersonate while the test's pipe is made.</summary>
    private static SafeAccessTokenHandle LowToken()
    {
        // TOKEN_ALL_ACCESS; a primary token copied as an impersonation token (SecurityImpersonation, TokenImpersonation).
        Assert.True(OpenProcessToken(GetCurrentProcess(), 0x000F01FF, out var token));
        try
        {
            Assert.True(DuplicateTokenEx(token, 0x02000000, 0, 2, 2, out var copy));
            var handle = new SafeAccessTokenHandle(copy);
            Assert.True(ConvertStringSidToSidW("S-1-16-4096", out var sid));
            try
            {
                // TokenIntegrityLevel, SE_GROUP_INTEGRITY.
                var label = new SidAndAttributes { Sid = sid, Attributes = 0x20 };
                Assert.True(SetTokenInformation(copy, 25, ref label, Marshal.SizeOf<SidAndAttributes>() + GetLengthSid(sid)));
            }
            finally
            {
                LocalFree(sid);
            }

            return handle;
        }
        finally
        {
            CloseHandle(token);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SidAndAttributes
    {
        public nint Sid;
        public uint Attributes;
    }

    [DllImport("kernel32.dll")]
    private static extern nint GetCurrentProcess();

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(nint process, uint access, out nint token);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool DuplicateTokenEx(nint token, uint access, nint attributes, int level, int type, out nint duplicate);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool ConvertStringSidToSidW(string text, out nint sid);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool SetTokenInformation(nint token, int kind, ref SidAndAttributes value, int length);

    [DllImport("advapi32.dll")]
    private static extern int GetLengthSid(nint sid);

    [DllImport("kernel32.dll")]
    private static extern nint LocalFree(nint memory);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(nint handle);
}
