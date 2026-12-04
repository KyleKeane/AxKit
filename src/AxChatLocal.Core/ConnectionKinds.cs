namespace AxChatLocal.Core;

/// <summary>
/// A kind of connection (SPEC.md CH-2.1): its row in the list of kinds, the first of a new connection's two steps, the
/// title a new connection of it starts with, and its defaults: whether axChatLocal starts the server itself (CH-10; the
/// page of llama.cpp), else the page of a server that is already running, with the dialect and the address it starts
/// with.
/// </summary>
public sealed record ConnectionKind(string Row, string Title, bool Started, string Dialect, string Address);

/// <summary>
/// The kinds of connection, the one table of them (CH-2.1): a new connection is two steps, the kind from this list and
/// then the kind's page, so that a later kind is one more row here and one more page in the window.
/// </summary>
public static class ConnectionKinds
{
    /// <summary>llama.cpp's server, started by axChatLocal on this computer (CH-10).</summary>
    public static readonly ConnectionKind LlamaCpp = new(
        "llama.cpp on this computer, started by axChatLocal", "llama.cpp on this computer", true, Dialects.LlamaCpp.Name, string.Empty);

    /// <summary>A server that is already running on this computer or the local network, at its address; llama.cpp's own address first.</summary>
    public static readonly ConnectionKind Running = new(
        "A server that is already running", "A running server", false, Dialects.LlamaCpp.Name, Dialects.LlamaCpp.DefaultAddress);

    /// <summary>The kinds in the list's order.</summary>
    public static readonly IReadOnlyList<ConnectionKind> All = [LlamaCpp, Running];

    /// <summary>The kind of a saved connection.</summary>
    public static ConnectionKind Of(KeptConnection saved) => saved.Started ? LlamaCpp : Running;
}
