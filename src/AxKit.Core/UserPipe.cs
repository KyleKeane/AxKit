using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;

namespace AxKit.Core;

/// <summary>
/// A named pipe for the current user alone (security audit S-11), the one place for every pipe of axKit's own: made
/// with an access list that lets this user's processes in and denies every client over the network
/// (<see cref="Security"/>), and connected to only when this user owns it (<see cref="Connect(string, PipeDirection, int)"/>).
/// The two together keep other Windows accounts out with no secret: another account can neither open this user's pipe
/// nor stand in for it under its name. A program of this same account is not defended against (bundle AX-11.13).
/// From the automation channel on its second use, the MCP pipes (docs/axKit/mcp.md MC-6.2, MC-6.3), 2026-10-24; in
/// AxKit.Core since 2026-12-02, when the relays of Claude Code's questions and events, which load nothing of the
/// windows, came to connect through it too.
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
        security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
        security.AddAccessRule(new PipeAccessRule(user, PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance, AccessControlType.Allow));
        return security;
    }

    /// <summary>
    /// A pipe of axKit's own by its name, connected within <paramref name="timeoutMs"/>, and given only when this user
    /// owns it (the second look at d439333f, M1): a pipe's name is free for anyone to make, another Windows account
    /// included, and until 2026-12-02 a pipe of the right name was written to and believed whoever served it. Null for
    /// a pipe another identity owns, with nothing written to it; it throws as <c>Connect</c> does when the pipe is not
    /// there in time. Every client of an axKit pipe connects here (<c>PipeClientTests</c>); the test runner's client
    /// holds the same comparison through .NET's <see cref="PipeOptions.CurrentUserOnly"/>.
    /// </summary>
    public static NamedPipeClientStream? Connect(string name, PipeDirection direction, int timeoutMs) => Connect(name, direction, timeoutMs, User());

    /// <summary>As above, for the owner <paramref name="owner"/>: the tests' seam, since a pipe of another account cannot be staged.</summary>
    public static NamedPipeClientStream? Connect(string name, PipeDirection direction, int timeoutMs, SecurityIdentifier owner)
    {
        // Outside call, pipe, AI tools, Claude Code events, Claude Code questions: the one place a pipe of axKit's own
        // is connected to, on this computer and never over the network; which pipe and why is said at each call of
        // Connect, in its own comment. Identification: the server may learn who connected, and may not act as them.
        var pipe = new NamedPipeClientStream(".", name, direction, PipeOptions.None, TokenImpersonationLevel.Identification);
        try
        {
            pipe.Connect(timeoutMs);
            if (pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)) is SecurityIdentifier served && served == owner)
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

    /// <summary>The process that connected to a pipe this process serves; null when Windows cannot say. For a record of who asked, never a gate.</summary>
    public static uint? ClientOf(NamedPipeServerStream pipe) =>
        GetNamedPipeClientProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out var id) ? id : null;

    /// <summary>The longest line a request is: 64 KB (security audit S-56).</summary>
    public const int MaxRequest = 65_536;

    /// <summary>
    /// A line of the other end's, at most <paramref name="max"/> characters (security audit S-56; from the MCP channel
    /// on its second use, the automation channel): no request of either pipe is longer than <see cref="MaxRequest"/>,
    /// and a longer line is not read into memory, whoever sends it; null at the end of the stream or past the cap,
    /// which ends the exchange. A window's answer to the AI tools' broker has a cap of its own.
    /// </summary>
    public static string? ReadLine(StreamReader reader, int max = MaxRequest)
    {
        var line = new System.Text.StringBuilder();
        while (reader.Read() is var c and >= 0)
        {
            if (c == '\n')
            {
                return line.ToString().TrimEnd('\r');
            }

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
}
