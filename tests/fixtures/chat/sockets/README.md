# Windows' socket tables, for axChat's watchdog

The bytes Windows' `GetExtendedTcpTable` and `GetExtendedUdpTable` wrote (docs/axChat/local-system.md section 6;
`AxChat.Core/SocketTable`), so that the watchdog's reading of the tables is tested from Windows' own layout and never
from the live table in a unit test. Captured on 2026-11-30 on the development computer (Windows 11, x64) by a probe of
one process that held, at the moment of the capture, the sockets below; each file keeps the table's count and the rows
of that process alone, sliced from the table as Windows wrote it (every other process's rows left out, the count set
to the rows kept).

| File | Table | Rows |
| :-- | :-- | :-- |
| `tcp4.bin` | `MIB_TCPTABLE_OWNER_PID`, `AF_INET`, `TCP_TABLE_OWNER_PID_ALL` | a listener on 127.0.0.1:57652; a connection from 127.0.0.1:57654 to it and the listener's side of it; a connection being made (`SYN_SENT`) from 192.0.2.10:57656 to 192.0.2.10:9 |
| `tcp6.bin` | `MIB_TCP6TABLE_OWNER_PID`, `AF_INET6`, `TCP_TABLE_OWNER_PID_ALL` | a listener on [::1]:57653; a connection from [::1]:57655 to it and the listener's side of it |
| `udp4.bin` | `MIB_UDPTABLE_OWNER_PID`, `AF_INET`, `UDP_TABLE_OWNER_PID` | a socket bound to 127.0.0.1:54315 |
| `udp6.bin` | `MIB_UDP6TABLE_OWNER_PID`, `AF_INET6`, `UDP_TABLE_OWNER_PID` | a socket bound to [::1]:54316 |

The process's id in every row is 1064. The one change made by hand: the connection being made went to a closed port
of the computer's own network address (nothing left the computer), and that address, in its local and its remote
field, was replaced by 192.0.2.10, an address kept for documentation (RFC 5737), so that no address of the computer
is in the repository.
