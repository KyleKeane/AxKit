# axPass: the KeePass format and the command-line tool, from their sources

The record of the format and of the tool that axPass's specification (`docs/axPass/SPEC.md`) and its code cite;
section 8 is what the tool was seen to do. Read on 2026-10-23 from three pages; each fact below is what a page says, and what the pages leave open is listed as open, not filled in
from memory. Check the pages again before relying on a fact anew: the format is KeePass's, the tool KeePassXC's, and
both change.

- KDBX File Format Specification: https://keepass.info/help/kb/kdbx.html (describes version 4.1, no date shown)
- KDBX 4 (the changes from 3.1): https://keepass.info/help/kb/kdbx_4.html
- KDBX 4.1 (the changes from 4.0): https://keepass.info/help/kb/kdbx_4.1.html
- keepassxc-cli manual: https://github.com/keepassxreboot/keepassxc/blob/develop/docs/man/keepassxc-cli.1.adoc

KeePassium, the phone app the idea came from, has no format of its own: it reads and writes KDBX like every
KeePass client. There is no formal standard; the specification page, KeePass's source and the XML schema
`KDBX_XML.xsd` are the definition.

Decided and not built (the maintainer, 2026-12-23 to 2026-12-25; `docs/axPass/SPEC.md` section 10): the tool
described here stays the engine of a `.kdbx` only until axKit's own handling of the format takes its place, after
6 (his answer of 2026-12-25), in stages, aimed at compatibility with KeePassium Pro on a phone. These notes are then the record that
handling is written and tested from, against files KeePassXC wrote. axKit's own protected store, of layer d, is
not in this format: it is a sealed format of axKit's own, and a KeePass database keeps its own password.

## 1. Versions

| Version | Since | What it brought |
|---|---|---|
| KDBX 3.1 | before KeePass 2.35 | AES-KDF only, Salsa20 inner stream, SHA-256 hash of the plain data per block |
| KDBX 4.0 | KeePass 2.35 | Argon2, ChaCha20, the header HMAC, HMAC-SHA-256 per encrypted block, attachments in a binary inner header |
| KDBX 4.1 | KeePass 2.48 | group tags, `QualityCheck`, previous parent groups, custom icon names and times, custom data times |

KeePass writes the newest version only when the database uses something of it (an Argon2 KDF or ChaCha20 for 4.0;
a group tag, a disabled quality check, a named icon or a timed custom data item for 4.1), because some ports do not
read 4.1 yet. A client therefore meets all three versions.

## 2. The file, in order

All numbers are little-endian.

1. **Signature**: UInt32 `0x9AA2D903`, then UInt32 `0xB54BFB67`.
2. **Version**: UInt32, the high word the major version, the low word the minor; 4.1 is `0x00040001`.
3. **Outer header**: fields of a 1-byte ID, a 4-byte length (2 bytes in 3.1) and the data:

   | ID | Field | Content |
   |---|---|---|
   | 0 | End of header | `0D 0A 0D 0A`, once, last |
   | 2 | Cipher | UUID: `31C1F2E6BF714350BE5805216AFC5AFF` AES-256-CBC with PKCS #7 padding; `D6038A2B8B6F4CB5A524339A31DBB59A` ChaCha20 (RFC 8439) |
   | 3 | Compression | UInt32: 0 none, 1 GZip |
   | 4 | Master seed | 32 bytes, new on every save |
   | 7 | IV or nonce | 16 bytes for AES, 12 for ChaCha20, new on every save |
   | 11 | KDF parameters | a variant dictionary (below) |
   | 12 | Public custom data | a variant dictionary, unencrypted |

   IDs 1, 5, 6, 8, 9 and 10 belong to earlier versions (5 and 6 were 3.1's AES-KDF seed and rounds).
4. **SHA-256 of the header**: against accidental damage only.
5. **HMAC-SHA-256 of the header**: a wrong password or a changed header is found here, before any decryption.
6. **The payload** as an HMAC block stream: each block is HMAC-SHA-256(*i* ‖ *s* ‖ *C*) (32 bytes), the size *s*
   (Int32), then *s* bytes of ciphertext *C*; *i* is the block's UInt64 index, counted, not stored. A block of size 0
   ends the stream. KeePass writes 1 MiB blocks. Encrypt-then-MAC: the HMAC covers the ciphertext.
7. Decrypted (and decompressed if field 3 says so), the payload is the **inner header** followed by the **XML**.

### Variant dictionary

A UInt16 version (`0x0100` now; a higher high byte means refuse the file), then items, then a zero byte. An item is
a 1-byte type, an Int32 key length, the key (UTF-8), an Int32 value length, the value. Types: `0x04` UInt32, `0x05`
UInt64, `0x08` Boolean, `0x0C` Int32, `0x0D` Int64, `0x18` String (UTF-8), `0x42` bytes.

### Key derivation functions

The dictionary's `$UUID` names the KDF:

| KDF | UUID | Parameters |
|---|---|---|
| AES-KDF | `C9D9F39A628A4460BF740D08C18A4FEA` | `S` salt (32 bytes), `R` rounds (UInt64) |
| Argon2d | `EF636DDF8C29444B91F7A9A403E30A0C` | `V` version (UInt32, `0x10` or `0x13`, `0x13` recommended), `S` salt (8 to `0x3FFFFFFF` bytes, 32 recommended), `I` iterations (UInt64), `M` memory in bytes (UInt64), `P` parallelism (UInt32) |
| Argon2id | `9E298B1956DB4773B23DFC3EC6F0A1E6` | the same as Argon2d |

## 3. The keys

- **Composite key** *R*: SHA-256 over these parts in order, each one optional: SHA-256 of the master password
  (UTF-8); the key file's key; a key provider plugin's key; the Windows user account key (DPAPI).
- **Transformed key** *T*: *R* through the KDF.
- **Encryption key**: SHA-256(*S* ‖ *T*), *S* the master seed (its first bytes when the cipher wants fewer).
- **HMAC base key** *K*: SHA-512(*S* ‖ *T* ‖ `0x01`).
- **Block *i*'s HMAC key**: SHA-512(*i* ‖ *K*), *i* as UInt64.
- **Header HMAC key**: the same with *i* = `0xFFFFFFFFFFFFFFFF`.

## 4. Inside the payload

**Inner header** fields: a 1-byte type, an Int32 length, the data.

| Type | Field | Content |
|---|---|---|
| 0 | End | empty, last |
| 1 | Inner cipher | Int32: 2 Salsa20, 3 ChaCha20 (the default) |
| 2 | Inner key | 32 bytes for Salsa20, 64 for ChaCha20 |
| 3 | Attachment | a flag byte (`0x01`: keep protected in memory), then the file's bytes |

The **inner cipher** keeps protected fields, the password above all, encrypted inside the XML even after the file
is opened. ChaCha20: *H* = SHA-512(inner key), the key *H*[0..31], the nonce *H*[32..43]. Salsa20: the key
SHA-256(inner key), the fixed nonce `E8 30 09 4B 97 20 5D 2A`.

The **XML** is the database: groups and entries (an entry's fields, its history, its times), `Meta`, deleted
objects. The structure is in `KDBX_XML.xsd`, which these pages do not reproduce. Times in 4.x are Base64 of an
Int64 count of seconds since 0001-01-01 00:00 UTC.

## 5. What this means for axPass

.NET has AES, SHA-256, SHA-512, HMAC and GZip. It has no Argon2 and no ChaCha20 on its own (only
ChaCha20-Poly1305), so reading a KDBX 4 file without a library means writing Argon2 and ChaCha20 here: the two
security-critical pieces the plan says are never reimplemented. Hence the plan's engine, KeePassXC's command-line
tool, below. Should that tool not work out, the fallback to weigh is a reader written from this page with its own
test vectors, not a library.

## 6. keepassxc-cli, per its manual

- Commands: `add`, `analyze` (offline HIBP check), `attachment-export`, `attachment-import`, `attachment-rm`,
  `clip`, `close`, `db-create`, `db-edit`, `db-info`, `diceware`, `edit`, `estimate`, `exit`/`quit`, `export`,
  `generate`, `help`, `import`, `ls`, `merge`, `mkdir`, `mv`, `open`, `rm`, `rmdir`, `search`, `show`.
- Global: `-k`/`--key-file <path>`, `--no-password`, `-y`/`--yubikey <slot[:serial]>`, `-q`/`--quiet` (no password
  prompt text and other secondary output), `--debug-info`.
- `show`: `-a`/`--attributes <name>` (repeatable), `-s`/`--show-protected`, `--all`, `--show-attachments`,
  `-t`/`--totp`.
- `clip`: an optional timeout in seconds (default 10, 0 never clears), `-a`/`--attribute` (default the password),
  `-t`/`--totp`, `-b`/`--best`.
- `ls`: `-R`/`--recursive`, `-f`/`--flatten` (one line per entry with its group path).
- `add` and `edit`: `-u`/`--username`, `--url`, `--notes`, `-p`/`--password-prompt`, `-g`/`--generate`; `edit` also
  `-t`/`--title`.
- `generate`: `-L`/`--length` (default 16), `-l`, `-U`, `-n` (on by default), `-s`/`--special`, `-e`/`--extended`,
  `-x`/`--exclude <chars>`, `--exclude-similar`, `--every-group`.
- `db-create`: `-p`/`--set-password`, `--set-key-file <path>`, `-t`/`--decryption-time <ms>`.
- `export`: `-f`/`--format xml|csv`.
- `open`: an interactive mode for several commands on one database, left with `close`, `exit` or `quit`; one process
  per open database instead of one per command, which would also hold the password only once.

## 7. Open, to settle by trying the tool

- ~~How the master password reaches the tool from another program.~~ Settled from the source on 2026-10-24
  (`src/cli/Utils.cpp`, tag 2.8.0): `Utils::getPassword` turns the echo off, reads one line from standard input
  (`in.readLine()`) and turns the echo back on; nothing requires a console, so a pipe works, and `-q` sends the prompt
  to nowhere instead of standard error. The password is the line without its line end. Still to see by running it:
  that the echo calls do not fail on a pipe under Windows.
- The portable build (`KeePassXC-2.8.0-x64.zip`) needs the Microsoft Visual C++ runtime, which it carries as
  `vc_redist.x64.exe` but does not install: on a computer without it, `keepassxc-cli.exe` ends at once with
  0xC0000135 (a DLL not found). The installer (`.msi`) installs the runtime, and needs administrator rights.
- The exact output formats of `ls`, `show` and `search`, for parsing.
- Whether `open`'s interactive mode suits a window better than one process per command.
- The manual lists `-q`/`--quiet` with a `<path>` argument that does not fit its description; try it.

## 8. Tried on 2026-10-24 (KeePassXC 2.8.0 from winget, a throwaway database)

A program starting `keepassxc-cli.exe` with standard input, output and error redirected and no window, one process
per command, `-q` on every command that opens the database:

- **The password on a pipe works.** The master password is the first line of standard input. `db-create -p` reads
  it twice; `add -p` and `edit -p` read the entry's new password twice after it. With `-q` nothing is printed but the
  result; without it the prompts go to standard error ("Enter password to encrypt database (optional): ").
- **A wrong password** ends with exit code 1 and, with `-q`, nothing on either stream.
- **Speed**: 80 to 150 ms a command on a new database (AES-KDF, 1,000,000 rounds); a database with Argon2 takes its
  own key derivation time on every command.
- **`ls -R -f`**: one line per group and entry with its full path, a group ending in `/`, an empty group a line
  `<group>/[empty]`; the top level's entries first, then each group with its contents, in the database's order.
  `ls -R` indents by two spaces instead. Non-ASCII titles come through in UTF-8.
- **`show <entry>`**: `Title: …`, `UserName: …`, `Password: PROTECTED`, `URL: …`, `Notes: …` (a note of several lines
  goes on over the following lines), `Uuid: {…}`, `Tags: …`. `--all` printed the same for an entry without custom
  attributes. `show -a Password` prints the password itself without `-s`: the attribute's value, one line.
- **`edit -t <title> -u <name>`** renames and changes the user name; `mv <entry> <group>` says "Successfully moved
  entry … to group …" on standard output.
- **`edit` with an empty value** (asked of the tool again on 2026-11-21, 2.8.0): `edit --url ""` alone answers "Not
  changing any field for entry …" and ends with code 1; `edit --url "" -u bob` changes the user name, ends with
  code 0 and leaves the URL as it was, without a word. The tool has no way to empty a field of an entry, so axPass
  refuses such a change itself (SPEC PW-6.1).
- **`rm`** moves an entry to the group `Recycle Bin` (made by the first `rm`; `db-info` says "Recycle bin is
  enabled."); `rm` on an entry in it deletes it for good, without a question. **`rmdir`** moves a group, with its
  entries, into the Recycle Bin the same way.
- **`generate -L 20 -l -U -n -s`** prints one password and needs no database.
- `db-info` prints its dates in the system's format, so nothing should parse them.

- **A slash in a title** cannot be made: `add` with `a\/b` says "Could not create entry with path"; the tool's paths
  have no escape. axPass refuses a slash in a title.
- **`mv` moves entries only** ("Moves an entry to a new group"): a group in the Recycle Bin cannot be moved back by
  the tool. A group archived by axPass comes back only in KeePassXC's own window.
- **`clip <entry> 3`** from a program without a console exited after the 3 seconds with the clipboard empty, as when
  it clears itself; that it held the password meanwhile is still to be heard (the probe cleared the user's clipboard,
  so it was not tried again).

Tried again on 2026-11-27 (2.8.0), for the review's question of what the tool says of the Recycle Bin (SPEC PW-6.4b):

- **Which group is the bin is printed nowhere.** `db-info` has the one line "Recycle bin is enabled." (a new
  database has it before any group for the bin exists) and nothing of the group; `ls` lists the bin as a group like
  any other, by its name; `db-edit` has no option for the bin. `export` would print the whole database in clear
  text, passwords too, and is not used for it.
- **`rm` under `-q` prints nothing either way.** Without `-q` it says "Successfully recycled entry …" or
  "Successfully deleted entry …" on standard output, after the prompt; axPass runs every command with `-q` and reads
  what happened from `ls` before and after instead.
- **Two entries of one name in the bin are two lines of one path**, "Recycle Bin/Gmail" twice, and the path reaches
  the first, the one deleted earlier: `show "Recycle Bin/Gmail"` printed the older entry. So `mv` by that path moves
  the older one.
- **An entry cannot be reached by its Uuid**: `show <database> {uuid}`, with and without braces and hyphens, says
  "Could not find entry with path …".
- **A name without a slash is looked for in every group**: with "Email/Bank one" and no "Bank one" at the top,
  `show "Bank one"` printed the entry of the group, and `add "Bank one"` was refused, "Could not create entry with
  path Bank one." axPass named an entry at the top by its bare title; with one of that title at the top the tool
  takes that one first. Settled on 2026-12-18 (below): axPass gives every path with a slash in front.

Tried again on 2026-12-18 (keepassxc-cli 2.8.0, the version it prints), for a path that reaches the top alone
(SPEC PW-5.2) and for two entries of one name in a group (SPEC PW-6.8). A throwaway database with the groups
`Email`, `Email/Sub` and `Other` and the entry `Email/Bank one`, and none of that title at the top unless said:

| Command, as axPass sends it | With the slash in front | Without it |
| --- | --- | --- |
| `show "/Bank one"` (and `show -s -a Password`), none at the top | refused, "Could not find entry with path /Bank one." | `show "Bank one"` printed `Email/Bank one` |
| `show "/Bank one"`, one at the top too | the top one | the top one (found first) |
| `show "/Email/Bank one"` | the group's | the group's |
| `edit -u x "/Lonely"`, `Lonely` only in `Email` | refused | (not tried bare) |
| `edit -u`, `edit -p`, `edit -t "/Bank one"` with one at the top | the top one changed or renamed; the group's unchanged | |
| `rm "/Lonely"`, only in `Email` | refused, "Entry /Lonely not found." | |
| `rm "/Bank one"`, one at the top | the top one to the Recycle Bin; the group's stays | |
| `rm "/Recycle Bin/Bank one"` | deleted for good | |
| `mv "/Lonely" Other`, only in `Email` | refused | |
| `mv "/Bank one" "/Other"`, then `mv "/Other/Bank one" "/"` | moved there and back ("to group /Other", "to group /") | |
| `mv "/Recycle Bin/Bank one" "/"` | moved back to the top | |
| `mv … "/Sub"` (and `Sub` bare), `Sub` only inside `Email` | refused, "Could not find group with path /Sub." | refused too: a group is never looked for by its bare name |
| `add "/Bank one"` while `Email` holds the title | made at the top | `add "Bank one"` refused, "Could not create entry with path Bank one." |
| `mkdir "/Top2"`, `mkdir "/Email/Sub2"` | made | |
| `rmdir "/Sub2"`, `Sub2` only inside `Email` | refused, "Group /Sub2 not found." | refused too |
| `rmdir "/Email/Sub2"` | to the Recycle Bin | |
| `ls "/Email"` (axPass lists the whole database, `ls -R -f`, and no group) | the group's | `ls "/Sub"` and `ls "Sub"` refused |
| `add "/-dash"`, `show "/-dash"` | made and read as a path | |
| `show "A/Deep"` and `show "/A/Deep"`, `A` only inside `Email` | refused | refused: a path with a slash in it is read from the top either way |

So the bare title alone was looked for in every group (the tool adds the leading slash itself only to a path that
holds one already); with the slash every command axPass sends reaches the top alone, and the top `/` stays the move's
destination. `clip` is not used by axPass (PW-5.4) and was not tried. axPass gives every path so
(`KeePassCli.AsPath`), and the test `PassTests.The_tool_reads_a_path_with_the_slash_from_the_top_alone` holds
the table against the installed tool, so that a later tool that reads the slash otherwise fails there.

- **Two entries of one name in one group are made by the tool itself**: `add` refuses a second of the same path
  ("Could not create entry with path /Email/Bank one."), but `mv "/Other/Bank one" "/Email"` with the title there
  already, and `edit -t "Bank one" "/Email/Spare"`, each succeed without a word, and so does a move onto the top
  (`mv "/Other/Top" "/"` beside a top `Top`). `ls -R -f` lists them as as many lines of one path ("Email/Bank one"
  three times), and the path reaches the first the listing names, the one that was in the group before the
  others (`show` printed its user name). axPass shows them
  as one row that acts on neither, and makes none itself: its rename refuses a title the group holds, as New entry
  and Move to a group did, and Ctrl+Z moves nothing back into a group that holds one of its name (SPEC PW-6.8).

Tried again on 2026-12-18 (keepassxc-cli 2.8.0, the version it prints), for two groups of one name in one group
(SPEC PW-6.9). Throwaway databases in a folder of their own under the temporary folder, removed after; entries made
with `add` and no password, told apart by their titles alone:

| Command, as axPass would send it | What the tool did |
| --- | --- |
| `mkdir "/Bank"` with `Bank` there, and `mkdir "Bank"` | refused, code 1, "Group /Bank already exists!" (and "Group Bank already exists!") |
| `mv "/Spare" "/Bank"`, `mv "/Spare" "/"`, `Spare` a group | refused, "Could not find entry with path /Spare.": `mv` moves entries only |
| `edit -t Bank "/Spare"`, `Spare` a group | refused the same way: no command renames a group |
| `mkdir "/Old"`, `rmdir "/Old"`, `mkdir "/Old"`, `rmdir "/Old"` | both deletes succeed: two groups `Recycle Bin/Old`, each with what it held |
| `merge -q -s m n` of two copies of one database, each of which made `/Bank` and `/Outer/Bank` with entries `Same` and its own `OnlyM` or `OnlyN` | succeeds without a word: two `Bank` at the top and two `Bank` in `Outer` |

What `ls -R -f` prints for them: each group's line followed by what it holds, then the other's line followed by what
it holds, so one path for the two groups and one path for an entry title both hold:
`Bank/`, `Bank/Same`, `Bank/OnlyM`, `Bank/`, `Bank/Same`, `Bank/OnlyN` (and `ls -R` the same, indented). What the
tool reaches with them:

| Command | What it reached |
| --- | --- |
| `ls "/Bank"`, `ls "/Outer/Bank"`, `ls "/Recycle Bin/Old"` | the first group's contents alone |
| `add "/Bank/New"`, `mkdir "/Bank/NewSub"`, `mv "/Spare2/Mover" "/Bank"` | made in, or moved into, the first |
| `rmdir "/Bank"` | the first, with what it holds, to the Recycle Bin; again: the other, now the one of its name |
| `rmdir "/Recycle Bin/Old"` | the first deleted for good; the second stays |
| `rm "/Bank/Same"` (a title both hold) | the first group's `Same` to the Recycle Bin; the second's stays |
| `show "/Bank/OnlyN"`, `edit -u x "/Bank/OnlyN"`, `mv "/Bank/OnlyN" "/Spare2"` (only the second holds it) | the second's entry, read, changed and moved |
| `show "/Recycle Bin/Old/Second"` (only the second holds it) | the second's entry |
| `ls "/Outer/Bank/SubN"`, `mkdir "/Outer/Bank/SubN/Deep"` (`SubN` only in the second) | the second's group, listed and made in |

So the tool cannot tell the two apart: a group's path reaches the first group, and a path under it reaches whichever
group holds the first entry or group of that path, the second's too. Merging the two listings into one level, as
axPass did, showed the second group's entries under a path the tool takes to the first group's wherever both hold a
title, and counted both groups' contents in a count and a Delete question while `rmdir` removed the first alone.
axPass shows them as one row that is not entered, and sends nothing at or under that path (SPEC PW-6.9). The test
`PassTests.The_tool_makes_groups_of_one_name_and_cannot_tell_them_apart` holds these tables against the installed
tool (all but the indented `ls -R`, which axPass does not read), so that a later tool that changes them fails there.

Still not tried: custom attributes in `show`, Argon2's time.