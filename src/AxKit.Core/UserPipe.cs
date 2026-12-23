using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

namespace AxKit.Core;

/// <summary>
/// A named pipe for the current user alone (security rule SR-30), the one place for every pipe of axKit's own: made
/// with an access list that lets this user's processes in and denies every client over the network
/// (<see cref="Security"/>), and connected to only when this user owns it and it is not below Medium integrity
/// (<see cref="Connect(string, PipeDirection, int)"/>). The two together keep other Windows accounts out with no secret:
/// another account can neither open this user's pipe nor stand in for it under its name; nor can a program of this
/// account in an AppContainer or below Medium integrity. Any other program of this same account is not defended
/// against (bundle AX-11.13).
/// For the automation channel, whose runner (<c>AxAutomate.Core</c>) loads nothing of the windows and so finds it here,
/// in AxKit.Core, and the MCP pipes (docs/axKit/mcp.md MC-6.2, MC-6.3).
/// </summary>
public static class UserPipe
{
    /// <summary>The current user's security identifier, which the MCP pipes' names carry.</summary>
    public static SecurityIdentifier User()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User ?? throw new InvalidOperationException("No user for the pipe");
    }

    /// <summary>The access list: the user owns the pipe and may read, write and make instances; the network is denied.</summary>
    public static PipeSecurity Security()
    {
        var security = new PipeSecurity();
        var user = User();
        security.SetOwner(user);
        // Security rule SR-30: Every pipe of axKit's is open to this Windows account alone.
        security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
        security.AddAccessRule(new PipeAccessRule(user, PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance, AccessControlType.Allow));
        return security;
    }

    /// <summary>
    /// A pipe of axKit's own by its name, connected within <paramref name="timeoutMs"/>, and given only when this user
    /// owns it and its label is not below Medium integrity: a pipe's name is free for anyone to make, another Windows
    /// account and a sandboxed process of this one included, and without both checks a pipe of the right name would be
    /// written to and believed whoever served it. Null for a pipe another identity owns or a Low one made, with
    /// nothing written to it; it throws as <c>Connect</c> does
    /// when the pipe is not there in time. Every client of an axKit pipe connects here, the test runner's too
    /// (<c>UserPipeTests</c>).
    /// </summary>
    public static NamedPipeClientStream? Connect(string name, PipeDirection direction, int timeoutMs) => Connect(name, direction, timeoutMs, User());

    /// <summary>As above, for the owner <paramref name="owner"/>: the tests' seam, since a pipe of another account cannot be staged; the label's is <see cref="Trusted"/>.</summary>
    public static NamedPipeClientStream? Connect(string name, PipeDirection direction, int timeoutMs, SecurityIdentifier owner)
    {
        // Security rule SR-30: Every pipe of axKit's is open to this Windows account alone.
        // Outside call, pipe, axKit Tools, Test automation: the one place a
        // pipe of axKit's own is connected to, on this computer and never over the network; which pipe and why is
        // said at each call of Connect, in its own comment. Identification: the server may learn who connected, and may not act as them.
        var pipe = new NamedPipeClientStream(".", name, direction, PipeOptions.None, TokenImpersonationLevel.Identification);
        try
        {
            pipe.Connect(timeoutMs);
            // Security rule SR-30: Every pipe of axKit's is open to this Windows account alone.
            // The owner, and the label on the same handle: a process of this user at Low integrity (sandboxed, and no
            // AppContainer) makes a pipe this user owns, so the owner alone would let it in.
            if (pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) is SecurityIdentifier served && served == owner
                && Trusted(IntegrityOf(pipe)))
            {
                return pipe;
            }

            pipe.Dispose();
            return null;
        }
        catch (Exception)
        {
            pipe.Dispose();
            throw;
        }
    }

    /// <summary>The integrity of Low, the mandatory label's last part, as a sandboxed process of this user runs at.</summary>
    public const int LowIntegrity = 0x1000;

    /// <summary>The integrity of Medium, at which this user's programs run, and which a pipe without a label has.</summary>
    public const int MediumIntegrity = 0x2000;

    /// <summary>Whether a pipe of this <paramref name="integrity"/> is answered: Medium and above. The tests' seam beside the owner's.</summary>
    public static bool Trusted(int integrity) => integrity >= MediumIntegrity;

    /// <summary>
    /// The integrity of a pipe by its mandatory label, read on its own handle: the label's last part, Medium for a pipe
    /// with no label (Windows takes it so), and 0, Untrusted, when the label cannot be read, so that a pipe whose label
    /// is not known is never answered.
    /// </summary>
    public static int IntegrityOf(PipeStream pipe)
    {
        // SE_KERNEL_OBJECT, LABEL_SECURITY_INFORMATION.
        if (GetSecurityInfo(pipe.SafePipeHandle.DangerousGetHandle(), 6, 0x10, 0, 0, 0, out var sacl, out var descriptor) != 0)
        {
            return 0;
        }

        try
        {
            if (sacl == 0)
            {
                return MediumIntegrity;
            }

            // The access list: a header of 8 bytes, the count of its entries at 4; each entry its type, flags and size,
            // then for a label its mask and the label's SID, whose last part is the integrity.
            var count = Marshal.ReadInt16(sacl, 4);
            var entry = sacl + 8;
            for (var i = 0; i < count; i++)
            {
                var type = Marshal.ReadByte(entry);
                var flags = Marshal.ReadByte(entry, 1);
                // SYSTEM_MANDATORY_LABEL_ACE_TYPE, not INHERIT_ONLY_ACE.
                if (type == 0x11 && (flags & 0x08) == 0)
                {
                    var sid = entry + 8;
                    var parts = Marshal.ReadByte(sid, 1);
                    return parts == 0 ? 0 : Marshal.ReadInt32(sid, 8 + (4 * (parts - 1)));
                }

                entry += (ushort)Marshal.ReadInt16(entry, 2);
            }

            return MediumIntegrity;
        }
        finally
        {
            LocalFree(descriptor);
        }
    }

    /// <summary>The process that connected to a pipe this process serves; null when Windows cannot say. For a record of who asked, never a gate.</summary>
    public static uint? ClientOf(NamedPipeServerStream pipe) =>
        GetNamedPipeClientProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out var id) ? id : null;

    /// <summary>The longest line a request is: 64 KB (security rule SR-31).</summary>
    public const int MaxRequest = 65_536;

    /// <summary>
    /// A line of the other end's, at most <paramref name="max"/> characters (security rule SR-31; the MCP channel and
    /// the automation channel): no request of either pipe is longer than <see cref="MaxRequest"/>,
    /// and a longer line is not read into memory, whoever sends it; null at the end of the stream or past the cap,
    /// which ends the exchange. A window's answer to the broker of axKit Tools has a cap of its own.
    /// </summary>
    public static string? ReadLine(StreamReader reader, int max = MaxRequest) => ReadLine(reader.Read, max);

    /// <summary>
    /// As above, within the time <paramref name="token"/> gives: a client that connects
    /// and sends nothing holds a window's single instance only until then, when this throws
    /// <see cref="OperationCanceledException"/> and the instance can be disconnected and serve the next client. The
    /// pipe must be made with <see cref="PipeOptions.Asynchronous"/>, or the read cannot be cancelled.
    /// </summary>
    public static string? ReadLine(StreamReader reader, CancellationToken token, int max = MaxRequest)
    {
        var one = new char[1];
        return ReadLine(() => reader.ReadAsync(one.AsMemory(), token).AsTask().GetAwaiter().GetResult() == 0 ? -1 : one[0], max);
    }

    private static string? ReadLine(Func<int> read, int max)
    {
        var line = new System.Text.StringBuilder();
        while (read() is var c and >= 0)
        {
            if (c == '\n')
            {
                return line.ToString().TrimEnd('\r');
            }

            // Security rule SR-31: A request on an axKit pipe is at most 64 KB.
            if (line.Length >= max)
            {
                return null;
            }

            line.Append((char)c);
        }

        return line.Length > 0 ? line.ToString() : null;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetNamedPipeClientProcessId(nint pipe, out uint processId);

    [DllImport("advapi32.dll")]
    private static extern uint GetSecurityInfo(nint handle, int objectType, uint information, nint owner, nint group, nint dacl, out nint sacl, out nint descriptor);

    [DllImport("kernel32.dll")]
    private static extern nint LocalFree(nint memory);
}
