using System.Buffers.Binary;
using System.Net;
using System.Runtime.InteropServices;

namespace AxChat.Core;

/// <summary>Whether a row of Windows' socket tables is a TCP or a UDP socket.</summary>
public enum SocketProtocol
{
    Tcp,
    Udp,
}

/// <summary>
/// One row of Windows' socket tables (<see cref="SocketTable"/>): the protocol, the local address and port, the remote
/// address and port (<see cref="IPAddress.Any"/> and 0 for a listener and for UDP), the TCP state (0 for UDP) and the
/// id of the process that owns the socket.
/// </summary>
public sealed record SocketRow(SocketProtocol Protocol, IPAddress Local, int LocalPort, IPAddress Remote, int RemotePort, int State, int ProcessId)
{
    /// <summary>A socket that waits for others: a TCP listener, or a UDP socket, which takes what is sent to its address.</summary>
    public bool Waits => Protocol == SocketProtocol.Udp || State == SocketTable.Listen;
}

/// <summary>
/// Windows' tables of the sockets every process holds (docs/axChat/local-system.md section 6, the watchdog):
/// <c>GetExtendedTcpTable</c> and <c>GetExtendedUdpTable</c> of the IP Helper, for IPv4 and IPv6, with the owning
/// process of each row. The reading of the tables' bytes is pure and tested from bytes Windows wrote
/// (tests/fixtures/chat/sockets); <see cref="ReadAll"/> asks Windows for the four tables now. No request is made: the
/// tables are what this computer's own network stack holds.
/// </summary>
public static class SocketTable
{
    /// <summary>The TCP state of a listener (<c>MIB_TCP_STATE_LISTEN</c>).</summary>
    public const int Listen = 2;

    /// <summary>The TCP state of a connection being made (<c>MIB_TCP_STATE_SYN_SENT</c>).</summary>
    public const int SynSent = 3;

    /// <summary>The TCP state of a connection made (<c>MIB_TCP_STATE_ESTAB</c>).</summary>
    public const int Established = 5;

    // The size of one row of each table: MIB_TCPROW_OWNER_PID, MIB_TCP6ROW_OWNER_PID, MIB_UDPROW_OWNER_PID and
    // MIB_UDP6ROW_OWNER_PID. Each table is a count of four bytes and its rows after it.
    private const int Tcp4Row = 24;
    private const int Tcp6Row = 56;
    private const int Udp4Row = 12;
    private const int Udp6Row = 28;

    /// <summary>The rows of an IPv4 TCP table (<c>MIB_TCPTABLE_OWNER_PID</c>); a count larger than the bytes gives the rows they hold.</summary>
    public static List<SocketRow> ReadTcp4(ReadOnlySpan<byte> table)
    {
        var rows = new List<SocketRow>();
        for (var i = 0; i < Count(table, Tcp4Row); i++)
        {
            var row = table.Slice(4 + (i * Tcp4Row), Tcp4Row);
            rows.Add(new SocketRow(SocketProtocol.Tcp, new IPAddress(row.Slice(4, 4)), Port(row[8..]), new IPAddress(row.Slice(12, 4)), Port(row[16..]), Int(row), Int(row[20..])));
        }

        return rows;
    }

    /// <summary>The rows of an IPv6 TCP table (<c>MIB_TCP6TABLE_OWNER_PID</c>).</summary>
    public static List<SocketRow> ReadTcp6(ReadOnlySpan<byte> table)
    {
        var rows = new List<SocketRow>();
        for (var i = 0; i < Count(table, Tcp6Row); i++)
        {
            var row = table.Slice(4 + (i * Tcp6Row), Tcp6Row);
            rows.Add(new SocketRow(SocketProtocol.Tcp, new IPAddress(row[..16]), Port(row[20..]), new IPAddress(row.Slice(24, 16)), Port(row[44..]), Int(row[48..]), Int(row[52..])));
        }

        return rows;
    }

    /// <summary>The rows of an IPv4 UDP table (<c>MIB_UDPTABLE_OWNER_PID</c>).</summary>
    public static List<SocketRow> ReadUdp4(ReadOnlySpan<byte> table)
    {
        var rows = new List<SocketRow>();
        for (var i = 0; i < Count(table, Udp4Row); i++)
        {
            var row = table.Slice(4 + (i * Udp4Row), Udp4Row);
            rows.Add(new SocketRow(SocketProtocol.Udp, new IPAddress(row[..4]), Port(row[4..]), IPAddress.Any, 0, 0, Int(row[8..])));
        }

        return rows;
    }

    /// <summary>The rows of an IPv6 UDP table (<c>MIB_UDP6TABLE_OWNER_PID</c>).</summary>
    public static List<SocketRow> ReadUdp6(ReadOnlySpan<byte> table)
    {
        var rows = new List<SocketRow>();
        for (var i = 0; i < Count(table, Udp6Row); i++)
        {
            var row = table.Slice(4 + (i * Udp6Row), Udp6Row);
            rows.Add(new SocketRow(SocketProtocol.Udp, new IPAddress(row[..16]), Port(row[20..]), IPAddress.IPv6Any, 0, 0, Int(row[24..])));
        }

        return rows;
    }

    /// <summary>Every socket of this computer now, the four tables read from Windows; null when Windows gave one of them not, so that a check never passes on a table it did not read.</summary>
    public static List<SocketRow>? ReadAll()
    {
        if (Table(tcp: true, InterNetwork) is not { } tcp4 || Table(tcp: true, InterNetwork6) is not { } tcp6
            || Table(tcp: false, InterNetwork) is not { } udp4 || Table(tcp: false, InterNetwork6) is not { } udp6)
        {
            return null;
        }

        return [.. ReadTcp4(tcp4), .. ReadTcp6(tcp6), .. ReadUdp4(udp4), .. ReadUdp6(udp6)];
    }

    /// <summary>The rows the bytes hold: the count, or fewer when the bytes end before it.</summary>
    private static int Count(ReadOnlySpan<byte> table, int rowSize) =>
        table.Length < 4 ? 0 : (int)Math.Min((uint)Int(table), (uint)((table.Length - 4) / rowSize));

    private static int Int(ReadOnlySpan<byte> bytes) => BinaryPrimitives.ReadInt32LittleEndian(bytes);

    /// <summary>A port as the tables hold it: in network order in the first two bytes of its four.</summary>
    private static int Port(ReadOnlySpan<byte> bytes) => (bytes[0] << 8) | bytes[1];

    private const int InterNetwork = 2;
    private const int InterNetwork6 = 23;
    private const int TcpTableOwnerPidAll = 5;
    private const int UdpTableOwnerPid = 1;
    private const uint InsufficientBuffer = 122;

    /// <summary>One table from Windows, asked again while it grows between the size asked and the read; null when Windows refuses.</summary>
    private static byte[]? Table(bool tcp, int family)
    {
        var size = 0;
        for (var attempt = 0; attempt < 5; attempt++)
        {
            var buffer = size == 0 ? null : new byte[size];
            var result = tcp
                ? GetExtendedTcpTable(buffer, ref size, false, family, TcpTableOwnerPidAll, 0)
                : GetExtendedUdpTable(buffer, ref size, false, family, UdpTableOwnerPid, 0);
            if (result == 0 && buffer is not null)
            {
                return buffer;
            }

            if (result != InsufficientBuffer)
            {
                return null;
            }

            // Room for rows that come between this answer and the next read.
            size += 4096;
        }

        return null;
    }

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedTcpTable(byte[]? table, ref int size, bool order, int family, int tableClass, int reserved);

    [DllImport("iphlpapi.dll")]
    private static extern uint GetExtendedUdpTable(byte[]? table, ref int size, bool order, int family, int tableClass, int reserved);
}
