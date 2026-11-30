namespace AxGit.Core;

/// <summary>
/// What the reads of <see cref="GitTrustScan"/> gave: what in the repository is a risk, <paramref name="Found"/>, each
/// with its kind (<see cref="GitTrust"/>'s rules; those of the repositories inside it named with them), or, in
/// <paramref name="Problem"/>, why its files could not be read, with which nothing may run. <paramref name="Mark"/>: the mark of what it would run
/// (<see cref="GitTrust.Mark"/>), which a trust is kept with. <paramref name="Hooks"/>: every folder git may take for
/// the hooks folder of the repository opened (its own or the default one, and each one an included file names), as
/// full paths. <paramref name="InTree"/>: the settings whose program, or hooks folder, lies in the work tree, where a
/// switch or a pull can change it while git runs (T4); a changing command runs with them set aside
/// (<see cref="GitTrust.Overrides"/>). <paramref name="GitDir"/>: the git folder that was read for the repository
/// opened, which every run of git is given (P1). <paramref name="Programs"/>: each setting that names a program, with
/// its whole value, "core.sshcommand: ssh -v", for the notice (P5). <paramref name="Identity"/>: which folder the git
/// folder read is (<see cref="FolderIdentity"/>; the seventh pass, T1), read before the rest of the scan; a trust holds
/// only for the folder it was given in. <paramref name="SetAside"/>: the hooks axGIT cannot hash, and the hooks folders
/// it does not read, each as its risk is said (the eighth pass, N1); while there is one, a changing command runs with
/// no hooks at all, as with a hooks folder in the work tree. <paramref name="Identities"/>: the identity of every git
/// folder the scan read, in the mark (N3), the opened one's among them (the ninth pass, L4). <paramref name="SettingsHooks"/>:
/// the name of every hook of the settings (<c>lint</c> of <c>hook.lint.command</c> or <c>hook.lint.event</c>) in any file
/// the scan read, an included one or a submodule's among them, each turned off by its name in a run with no hooks
/// (<see cref="GitTrust.NoHooks"/>; the tenth pass, H-B).
/// </summary>
public sealed record TrustScan(IReadOnlyList<Risk> Found, string? Problem, string Mark = "", IReadOnlyList<string>? Hooks = null, IReadOnlyList<string>? InTree = null, string? GitDir = null, IReadOnlyList<string>? Programs = null, FolderIdentity? Identity = null, IReadOnlyList<string>? SetAside = null, IReadOnlyList<FolderIdentity>? Identities = null, IReadOnlyList<string>? SettingsHooks = null)
{
    /// <summary>Whether what the repository would run is known: its files could be read.</summary>
    public bool Known => Problem is null;

    /// <summary>
    /// Whether a trust of this scan may be kept between openings (L4 of the review's ninth pass): the opened git
    /// folder's identity lasts, and so does every other one in the mark, an inner repository's and the common folder's
    /// among them (<see cref="FolderIdentity.Lasting"/>). One on a FAT stick or a share, whose IDs may come again, keeps
    /// the trust to the session; until then only the opened one's was asked.
    /// </summary>
    public bool Lasting => Identity is { Lasting: true } && (Identities ?? []).All(identity => identity.Lasting);

    /// <summary>The identity that keeps a trust from lasting, for the notice's words (the opened git folder's, or the first other one that does not last); null where the trust lasts or no identity was read.</summary>
    public FolderIdentity? NotLasting => Identity is not { Lasting: true } ? Identity : (Identities ?? []).FirstOrDefault(identity => !identity.Lasting);

    /// <summary>The risks' words, as the notice says them, in the order found.</summary>
    public IReadOnlyList<string> Risks { get; } = [.. Found.Select(risk => risk.Words)];
}

/// <summary>
/// The reads that say what a repository would run (SPEC.md AG-1.6), before any git command runs in it, before and
/// after every command that changes it, and at F5 (AG-1.6b). No git command runs in the repository for it (the
/// review's fourth pass, T1): axKit's own code reads the files, each through <see cref="RepositoryFiles"/> (P2 of the
/// fifth pass: only in a positive local form), and git is run only as a parser of one settings file given by its
/// path (<see cref="GitTrust.ParserArguments"/>), with no repository (<c>GIT_DIR</c> a folder that does not exist),
/// which runs nothing.
///
/// What is read, of the repository opened and of every repository inside it:
/// <list type="bullet">
/// <item>its <c>.git</c> entry: a folder, or a file with the folder it names, which must be a repository by git's
/// own rule (<see cref="IsGitDirectory"/>: a HEAD that is a reference or an object id, a commondir that names a folder
/// there, objects and refs); for the repository opened anything else is the scan's problem, since git, run there,
/// would work on another repository or none (P1); a link there, or a folder outside the work tree, is a risk;</item>
/// <item>the <c>commondir</c> file of a linked work tree, the same way;</item>
/// <item>every entry of the <c>.git</c> folder for a link (never followed), the alternates, and the legacy
/// <c>remotes</c> and <c>branches</c> files git still obeys;</item>
/// <item>the settings files of the repository's own scopes (<c>config</c>, <c>config.worktree</c>) through the
/// parser, each setting's name and value, and the files its includes name, each relative one from the folder of the
/// file that names it (for the mark, and for what they set: an include is a risk by its name);</item>
/// <item>the hooks folders: the default one, or the one <c>core.hooksPath</c> names, and each one an included file
/// names;</item>
/// <item>the files the other settings name, for the mark and for <see cref="TrustScan.InTree"/>;</item>
/// <item>the index, for its gitlinks (<see cref="GitIndex"/>).</item>
/// </list>
/// The repositories inside are those git enters (P4 of the fifth pass; tried with git 2.53 on every command axGIT
/// has): the gitlinks of each repository's index and the paths its <c>.gitmodules</c> names, each followed into its
/// own index, <see cref="GitTrust.Deep"/> levels down; and those git keeps under <c>.git/modules</c>
/// (<see cref="ModuleFolders"/>), read after the others. An untracked folder the scan does not read: git runs nothing
/// inside one, but its status reads an untracked folder's <c>.git</c> file and the place it names, to tell whether the
/// folder holds a repository (the review's sixth pass, H4: a share it named was read), which is what trust allows
/// (<see cref="GitTrust.TrustLimit"/>); once Stage all has made one a gitlink, the check after it reads it. Until the
/// fifth pass the whole work tree was walked for <c>.git</c> entries.
///
/// Since the sixth pass (G1) what the scan finds is what the notice says, and no longer what decides whether the user
/// is asked: every repository is asked about once. It reads strictly and fails closed (G3): HEAD, commondir and a
/// <c>.git</c> file as bytes by git's rule, the index by <see cref="GitIndex"/>'s strict rule, every path in a
/// setting as git reads it or named; what it cannot read so is a risk named, or the repository is not opened.
///
/// Since the eighth pass (2026-11-28) what the mark cannot cover is never trusted silently: it is set aside, or the
/// repository is not opened. A hook it cannot hash is set aside on every changing command (N1); a repository inside
/// that cannot be read is not opened (N2), and <c>config.worktree</c> is read only where git reads it; every git
/// folder read is in the mark by its identity, read when its reading begins and compared at the end (N3, L1); an
/// entry only in the cloud is never opened (N4); and each risk carries the kind its adding code gave it (N5).
///
/// All of it runs off the caller's thread (root CLAUDE.md rule 3), with <see cref="AtOnce"/> repositories inside
/// read at a time.
/// </summary>
public static class GitTrustScan
{
    /// <summary>How many repositories inside are read at once.</summary>
    public const int AtOnce = 4;

    /// <summary>The scan, on a task of its own from its first step: the caller's thread waits for nothing of it. <paramref name="environment"/>: variables for the parser's runs (the tests' settings files).</summary>
    public static Task<TrustScan> ReadAsync(string root, CancellationToken cancellation = default, IReadOnlyDictionary<string, string>? environment = null) =>
        Task.Run(() => ReadOnTaskAsync(Path.GetFullPath(root), cancellation, environment), cancellation);

    /// <summary>
    /// Every git command the scans of this process ran, in order, for the class test (<c>GitTrustScanTests</c>):
    /// each one's argument list as given to <see cref="GitRunner"/>. Kept while <see cref="Record"/> is set.
    /// </summary>
    public static List<IReadOnlyList<string>>? Record { get; set; }

    private static readonly object RecordGate = new();

    /// <summary>
    /// The folder of the repository that holds <paramref name="path"/> (a folder, or a file whose folder is taken),
    /// found going up: the first folder with a <c>.git</c> entry. A <c>.git</c> folder counts only when it is a
    /// repository by git's own rule (<see cref="IsGitDirectory"/>); one that is not ends the look with none, since git
    /// would go on up to another repository, which was not read (P1 of the fifth pass: with a HEAD that was no
    /// reference, git ran the hooks of the repository above). A <c>.git</c> file or link is the repository's entry,
    /// which the scan reads or refuses. Null also when the path lies inside a repository's own folder or a bare
    /// repository, which have no work tree (AG-1.2). Read in C#, a link's own attributes and never what it points at.
    /// </summary>
    public static string? RootOf(string path)
    {
        try
        {
            var full = Path.GetFullPath(path);
            var start = RepositoryFiles.Attributes(full, full) is { } kind && kind.HasFlag(FileAttributes.Directory) ? full : Path.GetDirectoryName(full);
            for (var at = start; at is not null; at = Path.GetDirectoryName(at))
            {
                var dot = Path.Combine(at, ".git");
                if (RepositoryFiles.Attributes(dot, at) is { } entry)
                {
                    return entry.HasFlag(FileAttributes.ReparsePoint) || !entry.HasFlag(FileAttributes.Directory) || IsGitDirectory(dot, at) ? at : null;
                }

                if (IsGitDirectory(at, at))
                {
                    return null;
                }
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            // A path git could not use either.
        }

        return null;
    }

    /// <summary>
    /// Whether git takes <paramref name="folder"/> for a repository (git's own rule, setup.c): its HEAD is a
    /// reference (<c>ref: refs/…</c>) or an object id; its common folder, the one its <c>commondir</c> file names or
    /// itself, holds <c>objects</c> and <c>refs</c>. Every file read through <see cref="RepositoryFiles"/>, from
    /// <paramref name="root"/>, as bytes by git's rule (the sixth pass, H6: a HEAD with a byte order mark was read as
    /// text, the mark taken off, and git took no such folder for a repository): a commondir that names a place
    /// axGIT does not read, or is not written as git reads it, is no repository here.
    /// </summary>
    public static bool IsGitDirectory(string folder, string root)
    {
        if (RepositoryFiles.Bytes(Path.Combine(folder, "HEAD"), root, SmallFile) is not { } head || !IsHead(head))
        {
            return false;
        }

        var common = folder;
        if (RepositoryFiles.Attributes(Path.Combine(folder, "commondir"), root) is not null)
        {
            if (CommonOf(folder, root) is not { } named)
            {
                return false;
            }

            common = named;
        }

        return RepositoryFiles.Attributes(Path.Combine(common, "objects"), root) is not null && RepositoryFiles.Attributes(Path.Combine(common, "refs"), root) is not null;
    }

    /// <summary>The folder a commondir file names, as a full path, when it is written as git reads it and is a folder that exists and may be read; null otherwise.</summary>
    private static string? CommonOf(string folder, string root)
    {
        if (CommonText(folder, root) is not { } named)
        {
            return null;
        }

        try
        {
            var full = Path.GetFullPath(named, folder);
            return RepositoryFiles.Place(full, root) is not null && RepositoryFiles.Attributes(full, root) is { } kind && kind.HasFlag(FileAttributes.Directory) ? full : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    /// <summary>The path a git folder's commondir file holds, by git's rule (<see cref="PathIn"/>); null when it is not there or not written so.</summary>
    private static string? CommonText(string folder, string root) =>
        RepositoryFiles.Bytes(Path.Combine(folder, "commondir"), root, SmallFile) is { } bytes ? PathIn(bytes, 0) : null;

    /// <summary>The largest HEAD or commondir file read; git reads a HEAD's first 255 bytes, and one larger than this is no repository here.</summary>
    private const long SmallFile = 64 * 1024;

    /// <summary>The largest .git file read: git's own limit, 1 MB.</summary>
    private const long GitFileLargest = 1024 * 1024;

    /// <summary>
    /// A HEAD git reads as one (setup.c, validate_headref), from its first 255 bytes: "ref:", any of git's own
    /// whitespace (a space, a tab, a line end; nothing else, no byte order mark), and a name under refs/; or an object
    /// id, 40 hexadecimal digits at least (of 40 or 64), whatever follows them.
    /// </summary>
    private static bool IsHead(byte[] bytes)
    {
        var head = bytes.AsSpan(0, Math.Min(bytes.Length, 255));
        if (head.StartsWith("ref:"u8))
        {
            var rest = head[4..];
            while (rest.Length > 0 && rest[0] is (byte)' ' or (byte)'\t' or (byte)'\n' or (byte)'\r')
            {
                rest = rest[1..];
            }

            return rest.StartsWith("refs/"u8);
        }

        var digits = 0;
        while (digits < head.Length && char.IsAsciiHexDigit((char)head[digits]))
        {
            digits++;
        }

        return digits >= 40;
    }

    /// <summary>UTF-8 that refuses what is no UTF-8.</summary>
    private static readonly System.Text.UTF8Encoding Strict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>
    /// The path a commondir file, or a .git file after its "gitdir: " (<paramref name="skip"/> bytes), holds as git
    /// reads it (setup.c): the whole content less the line ends at its end. Null where the scan cannot be sure to read
    /// the path git reads (the sixth pass, H6, G3): nothing there, no UTF-8, a byte order mark, a control character
    /// in it (a second line among them), or whitespace at its start or end (a space git keeps, which Windows may
    /// drop). Such a file is not opened, or named as a risk, never read another way.
    /// </summary>
    private static string? PathIn(byte[] bytes, int skip)
    {
        var length = bytes.Length;
        while (length > skip && bytes[length - 1] is (byte)'\n' or (byte)'\r')
        {
            length--;
        }

        if (length <= skip)
        {
            return null;
        }

        string text;
        try
        {
            text = Strict.GetString(bytes, skip, length - skip);
        }
        catch (System.Text.DecoderFallbackException)
        {
            return null;
        }

        return text[0] == '﻿' || text.Any(char.IsControl) || char.IsWhiteSpace(text[0]) || char.IsWhiteSpace(text[^1]) ? null : text;
    }

    /// <summary>What one scan keeps while it reads: the repository's root, the computer it lies on, and what was found.</summary>
    private sealed class Reading(string root, string? computer, IReadOnlyDictionary<string, string>? environment, CancellationToken cancellation)
    {
        /// <summary>The repositories inside are read side by side, and each adds to the lists here.</summary>
        private readonly object _gate = new();

        public string Root { get; } = root;

        public string? Computer { get; } = computer;

        public IReadOnlyDictionary<string, string>? Environment { get; } = environment;

        public CancellationToken Cancellation { get; } = cancellation;

        public List<Risk> Risks { get; } = [];

        public List<string> Lines { get; } = [];

        public List<string> InTree { get; } = [];

        public List<string> Programs { get; } = [];

        public List<string> SetAside { get; } = [];

        public List<string> SettingsHooks { get; } = [];

        /// <summary>Why the repository is not opened; the first reason found (<see cref="Fail"/>), null while there is none.</summary>
        public string? Problem { get; private set; }

        public IReadOnlyList<string>? Hooks { get; set; }

        /// <summary>The identity of every git folder read (N3), by its full path, as read the first time: compared again at the scan's end (L1).</summary>
        private readonly Dictionary<string, FolderIdentity> _identities = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>The scan fails closed: the repository is not opened, for this reason (the first one given, whichever repository inside gave it).</summary>
        public void Fail(string problem)
        {
            lock (_gate)
            {
                Problem ??= problem;
            }
        }

        /// <summary>A risk found in the repository <paramref name="name"/> (empty for the one opened), its words named with it, its kind kept: the one way a risk is added (N5).</summary>
        public void Add(string name, Risk risk) => Add(name, [risk]);

        /// <summary>Risks found in the repository <paramref name="name"/>, as <see cref="Add(string, Risk)"/>.</summary>
        public void Add(string name, IEnumerable<Risk> risks)
        {
            lock (_gate)
            {
                Risks.AddRange(name.Length == 0 ? risks : risks.Select(risk => risk with { Words = GitTrust.Inside(name, [risk.Words])[0] }));
            }
        }

        public void Line(string line)
        {
            lock (_gate)
            {
                Lines.Add(line);
            }
        }

        /// <summary>
        /// The hash of a file whose content the mark relies on (N1 of the eighth pass): its SHA-256, or "none" where
        /// there is no such file. A file <see cref="RepositoryFiles.Hash"/> gives no hash of (a link, a file Windows
        /// would not let axGIT read, a place not read, a file only in the cloud) makes the scan's problem: no constant
        /// word stands for content in the mark.
        /// </summary>
        public string Hashed(string path)
        {
            var hash = RepositoryFiles.Hash(path, Root);
            if (!RepositoryFiles.IsContent(hash))
            {
                Fail($"axGIT cannot read {Shown(path)} ({RepositoryFiles.WhyNotHashed(hash)}), and what git would do depends on it, so it does not open the repository.");
            }

            return hash;
        }

        /// <summary>A file's content for the mark (T2 of the seventh pass): "file &lt;path&gt; &lt;hash&gt;", a risk that names the file then changes the mark with it; one with no hash the scan's problem (<see cref="Hashed"/>).</summary>
        public void Content(string path) => Line($"file {path} {Hashed(path)}");

        /// <summary>A setting's value for the mark: "value &lt;repository&gt; &lt;name&gt;=&lt;value&gt;", the name in git's own form and the value as written (T3).</summary>
        public void Value(string name, FileSetting setting) => Line($"value {name} {GitTrust.NameOfSetting(setting.Name)}={setting.Value}");

        /// <summary>A link as a risk, with its target as written in it for the mark (T2): another target, another mark.</summary>
        public Risk Link(string path)
        {
            var risk = new Risk(GitTrust.RiskKind.Link, GitTrust.Link(Shown(path)));
            Line($"link {path} {RepositoryFiles.LinkTarget(path, Root)}");
            return risk;
        }

        /// <summary>
        /// A hook, or every hook of a hooks folder, set aside on every changing command (N1): named as its risk, its
        /// reason in the mark, and a changing command run with no hooks while there is one.
        /// </summary>
        public void Aside(string name, string words, string line, GitTrust.RiskKind kind = GitTrust.RiskKind.HookSetAside)
        {
            var risk = new Risk(kind, words);
            Add(name, risk);
            Line(line);
            lock (_gate)
            {
                SetAside.Add(name.Length == 0 ? words : GitTrust.Inside(name, [words])[0]);
            }
        }

        /// <summary>H-A of the tenth pass: a settings file an include names that the scan does not parse; every hook is set aside, its path named and in the mark.</summary>
        public void IncludeAside(string name, string path) =>
            Aside(name, GitTrust.IncludeAside(path), $"include {path} not parsed, set aside", GitTrust.RiskKind.IncludeSetAside);

        /// <summary>H-B of the tenth pass: the hook of the settings a setting belongs to, by its name, for a run with no hooks.</summary>
        public void SettingsHook(string setting)
        {
            if (GitTrust.SettingsHookName(setting) is { } hook)
            {
                lock (_gate)
                {
                    SettingsHooks.Add(hook);
                }
            }
        }

        /// <summary>
        /// N3 of the eighth pass: a git folder read (the one opened, its common folder, each repository's inside), in
        /// the mark by its identity, "identity &lt;path&gt; &lt;file system&gt; &lt;volume&gt; &lt;file ID&gt;", so that a
        /// copy put in its place (the same content, another folder) is asked about again. One whose identity cannot be
        /// read makes the scan's problem. Gives the identity, read once per folder.
        /// </summary>
        public FolderIdentity? Identity(string path)
        {
            var full = Path.GetFullPath(path);
            lock (_gate)
            {
                if (_identities.TryGetValue(full, out var known))
                {
                    return known;
                }
            }

            if (RepositoryFiles.Identity(full, Root) is not { } identity)
            {
                Fail($"axGIT cannot tell which folder {Shown(full)} is, so it does not open the repository.");
                return null;
            }

            lock (_gate)
            {
                _identities.TryAdd(full, identity);
            }

            Line($"identity {full} {identity.Text}");
            return identity;
        }

        /// <summary>The identities of every git folder read (L4 of the ninth pass: a trust is kept only where all of them last).</summary>
        public IReadOnlyList<FolderIdentity> Identities()
        {
            lock (_gate)
            {
                return [.. _identities.Values];
            }
        }

        /// <summary>L1 of the eighth pass: every git folder's identity read again at the scan's end; one another folder now (swapped while it was read) makes the scan's problem.</summary>
        public void SameFolders()
        {
            KeyValuePair<string, FolderIdentity>[] read;
            lock (_gate)
            {
                read = [.. _identities];
            }

            foreach (var (path, identity) in read)
            {
                if (RepositoryFiles.Identity(path, Root) != identity)
                {
                    Fail($"The git folder {Shown(path)} changed while axGIT read it, so it does not open the repository.");
                }
            }
        }

        /// <summary>
        /// N4 of the eighth pass: whether <paramref name="path"/>, or a folder on its way, is marked as only in the cloud
        /// (<see cref="RepositoryFiles.InCloudOnTheWay"/>, read from the attributes alone, nothing opened), so that it
        /// is not read. Of the repository's own files (under its root, or <paramref name="own"/>: a file of the git
        /// folder of the repository opened, wherever that lies) that is the scan's problem; elsewhere the caller names
        /// it as a place not read.
        /// </summary>
        public bool InCloud(string path, bool own = false)
        {
            if (!RepositoryFiles.InCloudOnTheWay(path, Root))
            {
                return false;
            }

            Cloud(path, own);
            return true;
        }

        /// <summary>An entry known to be only in the cloud (N4): of the repository's own files (<see cref="InCloud"/>) the scan's problem.</summary>
        public void Cloud(string path, bool own)
        {
            if (own || RepositoryFiles.Under(Root, Path.GetFullPath(path)))
            {
                Fail($"{Shown(path)} is {GitTrust.OnlyInTheCloud}: axGIT fetches nothing before you trust a repository, so it does not open it.");
            }
        }

        public void Tree(string name, string setting)
        {
            lock (_gate)
            {
                InTree.Add(name.Length == 0 ? setting : GitTrust.Inside(name, [setting])[0]);
            }
        }

        public void Program(string name, string line)
        {
            lock (_gate)
            {
                Programs.Add(name.Length == 0 ? line : GitTrust.Inside(name, [line])[0]);
            }
        }

        public string? Elsewhere(string value) => GitTrust.ElsewhereOf(value, Computer, RepositoryFiles.IsNetworkDrive);

        /// <summary>Whether a full path lies in the work tree: under the root, and in no <c>.git</c> folder (git writes none of those on a checkout).</summary>
        public bool InWorkTree(string path)
        {
            var relative = Path.GetRelativePath(Root, path);
            return relative != "." && !relative.StartsWith("..", StringComparison.Ordinal) && !Path.IsPathRooted(relative)
                && !relative.Split(Path.DirectorySeparatorChar).Contains(".git", StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>A place as the notice names it: relative to the root where it lies under it, its full path otherwise.</summary>
        public string Shown(string path)
        {
            var relative = Path.GetRelativePath(Root, path);
            return relative.StartsWith("..", StringComparison.Ordinal) || Path.IsPathRooted(relative) ? path : relative.Replace('\\', '/');
        }
    }

    /// <summary>One repository to read: its name from the root (empty for the repository opened), its git folder, its work tree (none for one git keeps without), and how deep it lies.</summary>
    private sealed record Nested(string Name, string GitDir, string? WorkTree, int Depth);

    private static async Task<TrustScan> ReadOnTaskAsync(string root, CancellationToken cancellation, IReadOnlyDictionary<string, string>? environment)
    {
        var reading = new Reading(root, GitTrust.ComputerOf(root, RepositoryFiles.IsNetworkDrive), environment, cancellation);
        if (RepositoryFiles.Attributes(root, root) is null)
        {
            return new TrustScan([], $"{root} is not there.");
        }

        if (reading.InCloud(root, own: true))
        {
            return new TrustScan([], reading.Problem);
        }

        // The repository opened: its .git entry, which must be a repository by git's rule, then everything of it.
        var gitDir = Entry(reading, root, string.Empty);
        if (reading.Problem is not null || gitDir is null)
        {
            return new TrustScan([], reading.Problem ?? $"{root} holds no repository axGIT can read.");
        }

        // L1 of the eighth pass: which folder it is, read before anything in it, and compared at the end.
        var identity = reading.InCloud(gitDir, own: true) ? null : reading.Identity(gitDir);
        if (reading.Problem is not null)
        {
            return new TrustScan([], reading.Problem);
        }

        if (!IsGitDirectory(gitDir, root))
        {
            return new TrustScan([], $"Its git folder {gitDir} is not a repository as git reads one: git would work on another repository or on none.");
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { gitDir };
        var (common, inside) = await RepositoryAsync(reading, new Nested(string.Empty, gitDir, root, 0));
        if (reading.Problem is not null)
        {
            return new TrustScan([], reading.Problem);
        }

        // Level by level: each repository inside that a gitlink leads to read, with the work tree it was reached from,
        // and the gitlinks of its own index followed in their turn.
        var queue = new List<Nested>(inside.Where(one => seen.Add(one.GitDir)));
        async Task ReadAllAsync()
        {
            while (queue.Count > 0)
            {
                var next = new List<Nested>();
                foreach (var some in queue.Chunk(AtOnce))
                {
                    var read = await Task.WhenAll(some.Select(one => RepositoryAsync(reading, one)));
                    next.AddRange(read.SelectMany(one => one.Inside).Where(one => seen.Add(one.GitDir)));
                }

                queue = next;
            }
        }

        await ReadAllAsync();

        // Then the repositories git keeps under .git/modules that no gitlink led to, with or without a work tree: after
        // the others, so that one a gitlink leads to is read with its work tree (H3: its core.worktree is checked
        // against the folder it was reached from), also a submodule's own submodule.
        if (common is not null)
        {
            var modules = Path.Combine(common, "modules");
            if (RepositoryFiles.Attributes(modules, root) is { } kind && !kind.HasFlag(FileAttributes.ReparsePoint) && !reading.InCloud(modules, own: true))
            {
                var (found, tooDeep, cloud, notListed) = ModuleFolders(modules, root);
                foreach (var folder in cloud)
                {
                    reading.InCloud(folder, own: true);
                }

                foreach (var folder in notListed)
                {
                    reading.Fail(GitTrust.NotListed(reading.Shown(folder)));
                }

                queue = [.. found.Where(seen.Add).Select(folder => new Nested(Path.GetRelativePath(modules, folder).Replace('\\', '/'), folder, null, 1))];
                foreach (var folder in tooDeep)
                {
                    reading.Add(Path.GetRelativePath(modules, folder).Replace('\\', '/'), new Risk(GitTrust.RiskKind.TooDeep, GitTrust.TooDeep));
                }

                await ReadAllAsync();
            }
        }

        // L1 (the eighth pass): every git folder read is the folder it was when its reading began.
        reading.SameFolders();
        if (reading.Problem is not null)
        {
            return new TrustScan([], reading.Problem);
        }

        var risks = reading.Risks.Distinct().ToList();
        var lines = reading.Lines.Concat(risks.Select(risk => $"risk {risk.Kind} {risk.Words}"));
        return new TrustScan(risks, null, GitTrust.Mark(lines), reading.Hooks, [.. reading.InTree.Distinct(StringComparer.Ordinal)], gitDir, [.. reading.Programs.Distinct(StringComparer.Ordinal)],
            identity, [.. reading.SetAside.Distinct(StringComparer.Ordinal)], reading.Identities(), [.. reading.SettingsHooks.Distinct(StringComparer.Ordinal)]);
    }

    /// <summary>
    /// A work tree's <c>.git</c> entry, as the repository folder to read; null when it has none or names none (git
    /// runs nothing there), or when it is a risk read no further: a link, or a folder on another computer or in a
    /// place axGIT does not read. For the repository opened each of these is the scan's problem (P1: git would work
    /// on a folder that was not read).
    /// </summary>
    private static string? Entry(Reading reading, string worktree, string name)
    {
        var top = name.Length == 0;
        void Refuse(Risk risk)
        {
            if (top)
            {
                reading.Fail($"{char.ToUpperInvariant(risk.Words[0])}{risk.Words[1..]}, so axGIT does not open it.");
            }
            else
            {
                reading.Add(name, risk);
            }
        }

        var dot = Path.Combine(worktree, ".git");
        if (RepositoryFiles.Attributes(dot, reading.Root) is not { } kind)
        {
            if (top)
            {
                reading.Fail($"{worktree} holds no .git folder or file.");
            }

            return null;
        }

        // N4 (the eighth pass): a .git entry only in the cloud is not read; of the repository's own, the scan's problem.
        if (reading.InCloud(dot, own: top))
        {
            Refuse(new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.InTheCloud(reading.Shown(dot))));
            return null;
        }

        if (kind.HasFlag(FileAttributes.ReparsePoint))
        {
            Refuse(top ? new Risk(GitTrust.RiskKind.Link, "its .git is a link, which axGIT does not follow") : reading.Link(dot));
            return null;
        }

        if (kind.HasFlag(FileAttributes.Directory))
        {
            return Path.GetFullPath(dot);
        }

        // T2 (the seventh pass): a .git file's content is in the mark, so that every risk it gives changes with it.
        reading.Content(dot);

        // A .git file: the folder it names, worked out from its bytes alone, by git's rule (setup.c,
        // read_gitfile_gently): "gitdir: " with its one space, then the whole rest less its line ends (H6, G3).
        if (RepositoryFiles.Bytes(dot, reading.Root, GitFileLargest) is not { } read)
        {
            if (top)
            {
                reading.Fail("Its .git file could not be read.");
            }
            else
            {
                reading.Add(name, new Risk(GitTrust.RiskKind.GitFileNotRead, GitTrust.GitFileNotRead));
            }

            return null;
        }

        if (!read.AsSpan().StartsWith("gitdir: "u8) || PathIn(read, 8) is not { } named)
        {
            if (top)
            {
                reading.Fail("Its .git file is not written as git reads one, so axGIT does not open it.");
            }
            else
            {
                reading.Add(name, new Risk(GitTrust.RiskKind.GitFileNotRead, GitTrust.GitFileNotRead));
            }

            return null;
        }

        if (reading.Elsewhere(named) is { } host)
        {
            Refuse(new Risk(GitTrust.RiskKind.OnAnotherComputer, GitTrust.OnAnotherComputer("its .git file", host)));
            return null;
        }

        string? full;
        try
        {
            full = RepositoryFiles.Place(Path.GetFullPath(named, worktree), reading.Root);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            full = null;
        }

        if (full is null)
        {
            Refuse(new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace("its .git file")));
        }
        else if (reading.InCloud(full, own: top))
        {
            Refuse(new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.InTheCloud(reading.Shown(full))));
            return null;
        }

        return full;
    }

    /// <summary>
    /// One repository's folder read (the list of <see cref="GitTrustScan"/>), its risks named with its name (empty
    /// for the repository opened); gives its common folder, where the modules are, or null when it was not read, and
    /// the repositories inside it that its index and its <c>.gitmodules</c> name. A failure is the scan's problem, of
    /// the repository opened and, since the eighth pass (N2), of a repository inside too, named with it ("submodule
    /// zip: settings that could not be read"): a trust never covers settings axGIT could not read.
    /// </summary>
    private static async Task<(string? Common, IReadOnlyList<Nested> Inside)> RepositoryAsync(Reading reading, Nested one)
    {
        var (name, gitDir, workTree) = (one.Name, one.GitDir, one.WorkTree);
        var inside = name.Length > 0;
        (string?, IReadOnlyList<Nested>) Fail(string problem)
        {
            reading.Fail(inside ? $"{GitTrust.Inside(name, [GitTrust.NotRead])[0]} ({problem.TrimEnd('.')}), so axGIT does not open the repository." : problem);
            return (null, []);
        }

        var risks = new List<Risk>();
        var outside = new Risk(GitTrust.RiskKind.OutsideTheWorkTree, GitTrust.OutsideTheWorkTree);
        if (!RepositoryFiles.Under(reading.Root, gitDir))
        {
            risks.Add(outside);
        }

        if (RepositoryFiles.Attributes(gitDir, reading.Root) is not { } kind || !kind.HasFlag(FileAttributes.Directory))
        {
            reading.Add(name, risks);
            return Fail($"Its repository folder {gitDir} is not there.");
        }

        // N4 (the eighth pass): a git folder only in the cloud is not read; N3: its identity in the mark.
        if (reading.InCloud(gitDir, own: !inside))
        {
            return Fail($"Its repository folder {gitDir} is {GitTrust.OnlyInTheCloud}.");
        }

        reading.Identity(gitDir);

        // A linked work tree's common folder, named in its commondir file.
        var common = gitDir;
        if (RepositoryFiles.Attributes(Path.Combine(gitDir, "commondir"), reading.Root) is not null)
        {
            // Its content in the mark (T2 of the seventh pass), then read as git reads it (H6, G3); one written otherwise is not opened.
            reading.Content(Path.Combine(gitDir, "commondir"));
            if (CommonText(gitDir, reading.Root) is not { } commonPath)
            {
                reading.Add(name, [.. risks, new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace("its commondir file"))]);
                return Fail("Its commondir file is not written as git reads one, so axGIT does not open it.");
            }

            if (reading.Elsewhere(commonPath) is { } host)
            {
                reading.Add(name, [.. risks, new Risk(GitTrust.RiskKind.OnAnotherComputer, GitTrust.OnAnotherComputer("its commondir file", host))]);
                return Fail($"Its {GitTrust.OnAnotherComputer("commondir file", host)}, so axGIT does not open it.");
            }

            if (CommonOf(gitDir, reading.Root) is not { } commonFolder)
            {
                reading.Add(name, [.. risks, new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace("its commondir file"))]);
                return Fail("Its commondir file names no folder axGIT reads, so axGIT does not open it.");
            }

            common = commonFolder;
            if (!RepositoryFiles.Under(reading.Root, common) && !risks.Contains(outside))
            {
                risks.Add(outside);
            }

            if (reading.InCloud(common, own: !inside))
            {
                return Fail($"Its common folder {common} is {GitTrust.OnlyInTheCloud}.");
            }

            reading.Identity(common);
        }

        // Links anywhere in the folder, never followed; the repositories under modules are read as their own.
        foreach (var folder in new[] { gitDir, common }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            risks.AddRange(LinksIn(reading, folder, own: !inside));
        }

        // Each with its file's content in the mark (T2 of the seventh pass): another object store, another mark.
        foreach (var folder in new[] { gitDir, common }.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            foreach (var alternates in new[] { "alternates", "http-alternates" }.Select(file => Path.Combine(folder, "objects", "info", file)))
            {
                if (RepositoryFiles.Attributes(alternates, reading.Root) is not null)
                {
                    risks.Add(new Risk(GitTrust.RiskKind.Alternates, GitTrust.Alternates));
                    reading.Content(alternates);
                }
            }

            foreach (var legacy in new[] { "remotes", "branches" })
            {
                foreach (var file in FileNames(reading, Path.Combine(folder, legacy)))
                {
                    risks.Add(new Risk(GitTrust.RiskKind.Legacy, GitTrust.Legacy(legacy, file)));
                    reading.Content(Path.Combine(folder, legacy, file));
                }
            }
        }

        // The settings of the repository's own scopes, through git's parser, each file with its includes beside it
        // (L5: a relative include is resolved from the folder of the file that names it). config.worktree only where
        // git reads it (the eighth pass, N2, L3): extensions.worktreeConfig true in the config file itself, which git
        // reads for the repository's format, includes not followed; a file git ignores neither fails the scan nor
        // hides what the config holds.
        var settings = new List<FileSetting>();
        var named = new List<FileSetting>();
        var start = workTree ?? gitDir;
        var files = new List<string> { Path.Combine(common, "config") };
        for (var at = 0; at < files.Count; at++)
        {
            var file = files[at];
            if (RepositoryFiles.Attributes(file, reading.Root) is not { } fileKind)
            {
                // Not there: git reads none either.
                continue;
            }

            // A settings file that is a link (named above) or only in the cloud: what git reads there is in no mark (N1, N4).
            if (fileKind.HasFlag(FileAttributes.ReparsePoint) || RepositoryFiles.InCloud(fileKind))
            {
                reading.Add(name, risks);
                return Fail($"Its settings file {file} is {(fileKind.HasFlag(FileAttributes.ReparsePoint) ? GitTrust.ALink : GitTrust.OnlyInTheCloud)}, which axGIT does not read.");
            }

            if (await ParseAsync(reading, file) is not { } parsed)
            {
                reading.Add(name, risks);
                return Fail($"git could not read its settings file {file}.");
            }

            settings.AddRange(parsed);
            named.AddRange(parsed);
            named.AddRange(await IncludesAsync(reading, name, parsed, Path.GetDirectoryName(file)!, 0));
            if (at == 0 && WorktreeConfig(parsed))
            {
                files.Add(Path.Combine(gitDir, "config.worktree"));
            }
        }

        risks.AddRange(GitTrust.SettingRisks(settings, inside).Select(words => new Risk(GitTrust.RiskKind.Setting, words)));
        risks.AddRange(GitTrust.ValueRisks(settings, reading.Computer, RepositoryFiles.IsNetworkDrive));

        // T2 (the seventh pass): a risk in a value, of a harmless name too, marks that value.
        foreach (var setting in settings.Where(setting => GitTrust.ValueRisks([setting], reading.Computer, RepositoryFiles.IsNetworkDrive).Count > 0))
        {
            reading.Value(name, setting);
        }

        // H3 (the sixth pass): a repository inside works on the folder its core.worktree names, which git resolves from
        // its git folder; harmless only where that is the folder of the gitlink it was reached from, as git writes it.
        // Its values are marked (T2).
        if (inside && named.Any(IsWorkTree) && !named.Where(IsWorkTree).All(setting => setting.Value is { } value && workTree is not null
            && GitTrust.IsReadablePath(value, byGit: true) && Resolve(value, gitDir, byGit: true) is { } path
            && string.Equals(Path.TrimEndingDirectorySeparator(path), Path.TrimEndingDirectorySeparator(Path.GetFullPath(workTree)), StringComparison.OrdinalIgnoreCase)))
        {
            risks.Add(new Risk(GitTrust.RiskKind.WorkTreeElsewhere, GitTrust.WorkTreeElsewhere));
            foreach (var setting in named.Where(IsWorkTree))
            {
                reading.Value(name, setting);
            }
        }

        reading.Add(name, risks);

        // For the mark: every setting that is not harmless with its value; for the notice, each program with its value (P5);
        // for a run with no hooks, the name of every hook of the settings, of an included file too (H-B of the tenth pass).
        foreach (var setting in named.Where(setting => !GitTrust.IsInert(setting.Name, inside)))
        {
            reading.Value(name, setting);
            reading.SettingsHook(setting.Name);
            if (GitTrust.RunsAProgram(setting.Name) && setting.Value is not null)
            {
                reading.Program(name, $"{setting.Name}: {setting.Value}");
            }
        }

        // The hooks folders: core.hooksPath where the repository's own files or the files they include set it, git's
        // own otherwise (L5: an include may set it, also one whose condition holds only on some branches).
        // A hooks folder whose path the scan cannot read as git does (M1) is named, and no folder read in its place;
        // its hooks are set aside (N1 of the eighth pass).
        string? HooksFolder(string value)
        {
            if (GitTrust.IsReadablePath(value, byGit: true) && Resolve(value, start, byGit: true) is { } folder)
            {
                return folder;
            }

            reading.Add(name, new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace("core.hookspath")));
            reading.Aside(name, GitTrust.HooksAside(value.Length == 0 ? "\"\"" : value, RepositoryFiles.NotRead), $"hooks {value} not read, set aside");
            return null;
        }

        // L2 (the review's ninth pass): an empty value is git's value too, the last one counting (git 2.53 then runs no
        // hook at all, tried; another version need not); "" is no path axGIT reads, so its hooks are set aside.
        var ownHooks = settings.LastOrDefault(setting => IsHooksPath(setting) && setting.Value is not null)?.Value;
        var folders = new List<string?> { ownHooks is null ? Path.Combine(common, "hooks") : HooksFolder(ownHooks) };
        folders.AddRange(named.Except(settings).Where(setting => IsHooksPath(setting) && setting.Value is not null).Select(setting => HooksFolder(setting.Value!)));
        var hooksFolders = folders.OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var folder in hooksFolders)
        {
            HooksIn(reading, folder, name);
            if (reading.InWorkTree(folder))
            {
                reading.Tree(name, "core.hookspath");
            }
        }

        if (!inside)
        {
            reading.Hooks = hooksFolders;
        }

        // The files the other settings name: hashed for the mark, and a program in the work tree noted (T4). A hook of
        // the settings whose program is not hashed (a bare name the shell finds on the PATH, a path through ~, a place not
        // read) is set aside like a hook axGIT cannot hash (the tenth pass; N1): its content is in no mark. Since the
        // eleventh pass a hook of the settings is hashed only in the plain form, one path (H3), and a program setting that
        // names the work tree in any word, or holds what axGIT cannot follow, is set aside on the changing commands (M1).
        foreach (var setting in named.Where(setting => !GitTrust.IsInert(setting.Name, inside) && setting.Value is not null))
        {
            var value = setting.Value!;
            var words = GitTrust.PathWords(value);
            var hook = GitTrust.IsSettingsHookCommand(setting.Name) && value.Trim().Length > 0;
            var unhashed = hook ? GitTrust.HookFormAside(value) : null;
            if (GitTrust.RunsAProgram(setting.Name) && (GitTrust.CannotFollow(value) || GitTrust.Pieces(value).Any(piece => NamesTheWorkTree(reading, piece, start))))
            {
                reading.Tree(name, setting.Name);
            }

            // M1 (the sixth pass): a value with whitespace at an end, where a file of git's own may be named whole, is not read as git reads it.
            var notRead = new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace(setting.Name));
            if (words.Count > 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1])))
            {
                reading.Add(name, notRead);
                reading.Line($"file {value} not read");
                SettingsHookAside(hook, unhashed ?? RepositoryFiles.NotRead);
                continue;
            }

            foreach (var word in words)
            {
                if (reading.Elsewhere(word) is not null || word.Contains("://", StringComparison.Ordinal))
                {
                    unhashed ??= GitTrust.Elsewhere;
                    continue;
                }

                // H2 and L1 (the eleventh pass): a word through ~ or rooted without a drive is a place not read.
                if (!GitTrust.IsReadablePath(word, byGit: false) || Resolve(word, start, byGit: false) is not { } path)
                {
                    reading.Add(name, notRead);
                    reading.Line($"file {word} not read");
                    unhashed ??= RepositoryFiles.NotRead;
                    continue;
                }

                // N4 (the eighth pass): a file only in the cloud is not opened; under the root the scan's problem.
                if (RepositoryFiles.Place(path, reading.Root) is null || reading.InCloud(path))
                {
                    reading.Add(name, notRead);
                    reading.Line($"file {path} not read");
                    unhashed ??= RepositoryFiles.NotRead;
                    continue;
                }

                reading.Line($"file {path} {reading.Hashed(path)}");
                if (GitTrust.RunsAProgram(setting.Name) && reading.InWorkTree(path))
                {
                    reading.Tree(name, setting.Name);
                }
            }

            SettingsHookAside(hook, unhashed);
            void SettingsHookAside(bool isHook, string? why)
            {
                if (isHook && why is not null)
                {
                    reading.Aside(name, GitTrust.SettingsHookAside(setting.Name, why), $"settings hook {setting.Name}={setting.Value}: {why}, set aside");
                }
            }
        }

        // The repositories inside that git enters: the gitlinks of the index and the paths of .gitmodules (P4).
        var found = new List<Nested>();
        if (workTree is not null)
        {
            if (one.Depth >= GitTrust.Deep)
            {
                reading.Add(name, new Risk(GitTrust.RiskKind.TooDeep, GitTrust.TooDeep));
            }
            else
            {
                var paths = Gitlinks(reading, name, gitDir, settings).Concat(await ModulePathsAsync(reading, name, workTree)).Distinct(StringComparer.Ordinal);
                foreach (var path in paths)
                {
                    var folder = Path.Combine(workTree, path.Replace('/', Path.DirectorySeparatorChar));
                    var shown = reading.Shown(folder);
                    if (RepositoryFiles.Place(folder, reading.Root) is null || reading.InCloud(folder))
                    {
                        reading.Add(name, new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace("submodule " + path)));
                    }
                    else if (Entry(reading, folder, shown) is { } dir)
                    {
                        found.Add(new Nested(shown, dir, folder, one.Depth + 1));
                    }
                }
            }
        }

        return (common, found);
    }

    private static bool IsHooksPath(FileSetting setting) => setting.Name.Equals("core.hookspath", StringComparison.OrdinalIgnoreCase);

    private static bool IsWorkTree(FileSetting setting) => setting.Name.Equals("core.worktree", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Whether git reads a repository's config.worktree (the eighth pass, N2, L3): its config file's last
    /// <c>extensions.worktreeConfig</c> true by git's rule for a true or false (a name with no value, true, yes, on, a
    /// number other than 0). A value git would refuse is taken as true, so that the file is read, never missed.
    /// </summary>
    public static bool WorktreeConfig(IReadOnlyList<FileSetting> config)
    {
        if (config.LastOrDefault(setting => setting.Name.Equals("extensions.worktreeconfig", StringComparison.OrdinalIgnoreCase)) is not { } setting)
        {
            return false;
        }

        if (setting.Value is not { } value)
        {
            return true;
        }

        if (value.Length == 0 || value.Equals("false", StringComparison.OrdinalIgnoreCase) || value.Equals("no", StringComparison.OrdinalIgnoreCase) || value.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return !long.TryParse(value, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var number) || number != 0;
    }

    /// <summary>The gitlinks of a repository's index, and of the shared index a split index names; an index axGIT does not read is a risk (P4).</summary>
    private static IReadOnlyList<string> Gitlinks(Reading reading, string name, string gitDir, IReadOnlyList<FileSetting> settings)
    {
        var hashLength = settings.LastOrDefault(setting => setting.Name.Equals("extensions.objectformat", StringComparison.OrdinalIgnoreCase))?.Value?.Trim().Equals("sha256", StringComparison.OrdinalIgnoreCase) == true ? 32 : 20;
        var links = new List<string>();
        string? IndexOf(string file)
        {
            var path = Path.Combine(gitDir, file);
            if (RepositoryFiles.Attributes(path, reading.Root) is null)
            {
                return file == "index" ? null : "missing";
            }

            // N4: an index only in the cloud is not opened; of the repository's own, the scan's problem.
            if (reading.InCloud(path))
            {
                return "unknown";
            }

            if (RepositoryFiles.Bytes(path, reading.Root, GitIndex.Largest) is not { } bytes || GitIndex.Read(bytes, hashLength) is not { Known: true } entries)
            {
                return "unknown";
            }

            links.AddRange(entries.Gitlinks);
            return entries.SharedIndex;
        }

        var shared = IndexOf("index");
        if (shared is "unknown" || (shared is { } hex && IndexOf("sharedindex." + hex) is "unknown" or "missing"))
        {
            reading.Add(name, new Risk(GitTrust.RiskKind.IndexNotRead, GitTrust.IndexNotRead));
        }

        return links;
    }

    /// <summary>
    /// The paths a work tree's <c>.gitmodules</c> names (<c>submodule.&lt;name&gt;.path</c>), read through the parser,
    /// as they are; none when it has none. A path git's own check would not let in (<see cref="GitIndex.IsPath"/>:
    /// whitespace or a slash at its end, a backslash, a colon, a step up) is named as a place not read (G3), never
    /// read in another form.
    /// </summary>
    private static async Task<IReadOnlyList<string>> ModulePathsAsync(Reading reading, string name, string workTree)
    {
        var file = Path.Combine(workTree, ".gitmodules");
        if (RepositoryFiles.Attributes(file, reading.Root) is not { } kind || reading.InCloud(file))
        {
            return [];
        }

        // L-a of the tenth pass: a .gitmodules that is a link (its target in the mark, never read) or a folder is a place
        // not read, named, never skipped silently. The repositories git enters are the index's gitlinks, read above
        // whatever .gitmodules says: git 2.53 entered none that .gitmodules alone names (tried with a plain and a linked
        // one on status, diff, fetch --recurse-submodules=yes and status with submodule.recurse), so nothing fails closed.
        if (kind.HasFlag(FileAttributes.ReparsePoint))
        {
            reading.Add(name, reading.Link(file));
            return [];
        }

        if (kind.HasFlag(FileAttributes.Directory))
        {
            reading.Add(name, new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace(".gitmodules")));
            reading.Line($"gitmodules {file} a folder");
            return [];
        }

        var paths = new List<string>();
        foreach (var setting in (await ParseAsync(reading, file) ?? []).Where(setting => GitTrust.Shape(setting.Name) == "submodule.*.path" && setting.Value is { Length: > 0 }))
        {
            if (GitIndex.IsPath(setting.Value!) && !char.IsWhiteSpace(setting.Value![0]))
            {
                paths.Add(setting.Value!);
            }
            else
            {
                reading.Add(name, new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace(setting.Name)));
                reading.Value(name, setting);
            }
        }

        return paths;
    }

    /// <summary>
    /// The settings files the includes of <paramref name="settings"/> name, each hashed for the mark and read
    /// through the parser in its turn, a relative one from <paramref name="folder"/>, the folder of the file that
    /// names it, up to <see cref="GitTrust.Deep"/> levels; a path on another computer or in a place axGIT does not
    /// read is never read (a risk by its value). Every include counts, whatever its condition: git decides that at
    /// each command. Gives what they set, in order. Since the tenth pass (H-A) an include whose file the scan does not
    /// parse, for any reason (another computer, a link or a junction on the way, a <c>~</c> other than the user's own,
    /// a place not read, the cloud, deeper than the scan goes, a folder, a file git's parser could not read, an empty
    /// or missing value) sets every hook aside (<see cref="Reading.IncludeAside"/>): what it may set, a hooks folder or a
    /// hook of the settings, is not known. Only a file that is not there is no such include: git reads none either, and
    /// one put there later changes the mark ("none" becomes its hash).
    /// </summary>
    private static async Task<List<FileSetting>> IncludesAsync(Reading reading, string name, IReadOnlyList<FileSetting> settings, string folder, int depth)
    {
        var more = new List<FileSetting>();
        foreach (var include in settings.Where(setting => GitTrust.Shape(setting.Name) is "include.path" or "includeif.*.path"))
        {
            // H-A: an include with no path is not one the scan reads, whatever git makes of it.
            if (include.Value is not { Length: > 0 } value)
            {
                reading.IncludeAside(name, "\"\"");
                continue;
            }

            // As git reads it, untrimmed (M1): a path the scan cannot read as git does is named, and nothing read for it.
            if (reading.Elsewhere(value) is not null)
            {
                reading.Line($"include {value}");
                reading.IncludeAside(name, value);
                continue;
            }

            // N4 (the eighth pass): an included file only in the cloud is not opened; under the root the scan's problem.
            if (!GitTrust.IsReadablePath(value, byGit: true) || Resolve(value, folder, byGit: true) is not { } path || RepositoryFiles.Place(path, reading.Root) is null || reading.InCloud(path))
            {
                reading.Add(name, new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace(include.Name)));
                reading.Line($"include {value} not read");
                reading.IncludeAside(name, value);
                continue;
            }

            reading.Line($"include {path} {reading.Hashed(path)}");
            if (RepositoryFiles.Attributes(path, reading.Root) is not { } kind)
            {
                // Not there: git reads nothing either.
                continue;
            }

            if (depth >= GitTrust.Deep || kind.HasFlag(FileAttributes.ReparsePoint) || kind.HasFlag(FileAttributes.Directory) || await ParseAsync(reading, path) is not { } parsed)
            {
                reading.IncludeAside(name, reading.Shown(path));
                continue;
            }

            more.AddRange(parsed);
            more.AddRange(await IncludesAsync(reading, name, parsed, Path.GetDirectoryName(path)!, depth + 1));
        }

        return more;
    }

    /// <summary>
    /// A hooks folder: each hook a risk and hashed, the listing marked; a link there named and not followed, a place
    /// axGIT does not read named. Since the eighth pass (N1) what axGIT cannot hash is set aside on every changing
    /// command (<see cref="Reading.Aside"/>): a hook that is a link or another reparse point (its target, wherever it
    /// lies, the work tree among them, is never read), one Windows would not let axGIT read, one only in the cloud (N4;
    /// of the repository's own files the scan's problem), and every hook of a folder axGIT does not read (on another
    /// computer, a link, a place not read, the cloud). Since the ninth pass (2026-11-29) a folder axGIT cannot list, or
    /// whose attributes it cannot read, is never taken for empty: its hooks are set aside (M1); and each hook git knows
    /// (<see cref="GitTrust.HookNames"/>, with <see cref="GitTrust.HookExtension"/>) is read by its exact path beside
    /// the files the listing gives (L5), so that one reached by a short name is hashed or set aside too.
    /// </summary>
    private static void HooksIn(Reading reading, string folder, string name)
    {
        if (reading.Elsewhere(folder) is not null)
        {
            reading.Aside(name, GitTrust.HooksAside(folder, GitTrust.Elsewhere), $"hooks {folder} elsewhere, set aside");
            return;
        }

        if (RepositoryFiles.Place(folder, reading.Root) is not null && reading.InCloud(folder))
        {
            reading.Aside(name, GitTrust.HooksAside(reading.Shown(folder), GitTrust.OnlyInTheCloud), $"hooks {folder} in the cloud, set aside");
            return;
        }

        if (RepositoryFiles.Place(folder, reading.Root) is null)
        {
            if (RepositoryFiles.Attributes(folder, reading.Root) is { } link && link.HasFlag(FileAttributes.ReparsePoint))
            {
                reading.Add(name, reading.Link(folder));
                reading.Aside(name, GitTrust.HooksAside(reading.Shown(folder), GitTrust.ALink), $"hooks {folder} a link, set aside");
            }
            else
            {
                reading.Add(name, new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.NotReadPlace("core.hookspath")));
                reading.Aside(name, GitTrust.HooksAside(reading.Shown(folder), RepositoryFiles.NotRead), $"hooks {folder} not read, set aside");
            }

            return;
        }

        var (kind, missing) = RepositoryFiles.Look(folder, reading.Root);
        if (missing || kind is { } there && !there.HasFlag(FileAttributes.Directory))
        {
            reading.Line($"hooks {folder} none");
            return;
        }

        // M1 (the review's ninth pass): a folder axGIT cannot list is never taken for empty; git opens its hooks by name.
        if (kind is null || RepositoryFiles.Entries(folder, reading.Root) is not { } listed)
        {
            reading.Aside(name, GitTrust.HooksAside(reading.Shown(folder), GitTrust.CannotBeListed), $"hooks {folder} cannot be listed, set aside");
            return;
        }

        var entries = listed.OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).ToList();
        reading.Line($"hooks {folder}: {string.Join("/", entries.Select(entry => entry.Name))}");

        // L5 (the ninth pass): every file the listing gives that is a hook, and every name git knows read by its exact
        // path (with Git for Windows' extension too), whatever the listing says: a file reached by a short name is read.
        var names = entries.Where(entry => !entry.IsFolder && GitTrust.IsHook(entry.Name)).Select(entry => entry.Name)
            .Concat(GitTrust.HookNames.SelectMany(hook => new[] { hook, hook + GitTrust.HookExtension }))
            .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var file in names)
        {
            var path = Path.Combine(folder, file);
            var (hookKind, hookMissing) = RepositoryFiles.Look(path, reading.Root);
            if (hookMissing || hookKind is { } folderKind && folderKind.HasFlag(FileAttributes.Directory) && !folderKind.HasFlag(FileAttributes.ReparsePoint))
            {
                // Not there, or a folder, which git cannot start.
                continue;
            }

            if (hookKind is not { } attributes)
            {
                // H1 (the eleventh pass): a name Windows takes for another entry's short name is a place not read.
                var why = RepositoryFiles.Hash(path, reading.Root) == "not read" ? RepositoryFiles.NotRead : GitTrust.Unreadable;
                reading.Aside(name, GitTrust.HookAside(file, why), $"hook {path} {(why == GitTrust.Unreadable ? "unread" : "not read")}, set aside");
                continue;
            }

            if (RepositoryFiles.InCloud(attributes))
            {
                // Of the repository's own files the scan's problem; elsewhere set aside.
                reading.Cloud(path, own: false);
                reading.Aside(name, GitTrust.HookAside(file, GitTrust.OnlyInTheCloud), $"hook {path} in the cloud, set aside");
            }
            else if (attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                reading.Aside(name, GitTrust.HookAside(file, GitTrust.ALink), $"hook {path} a link to {RepositoryFiles.LinkTarget(path, reading.Root)}, set aside");
            }
            else if (RepositoryFiles.Hash(path, reading.Root) is var hash && RepositoryFiles.IsContent(hash))
            {
                reading.Add(name, new Risk(GitTrust.RiskKind.Hook, GitTrust.Hook(file)));
                reading.Line($"hook {path} {hash}");
            }
            else
            {
                reading.Aside(name, GitTrust.HookAside(file, GitTrust.Unreadable), $"hook {path} {hash}, set aside");
            }
        }
    }

    /// <summary>
    /// The links in a repository's folder, each a risk; never followed. The folder is walked <see cref="GitTrust.TreeDeep"/>
    /// levels down, and <c>modules</c> at its top is left to the repositories under it, each read as its own. An entry
    /// only in the cloud (N4 of the eighth pass) is not looked into: of the repository's own files (<paramref name="own"/>:
    /// the git folder of the one opened, wherever it lies) the scan's problem, elsewhere a place not read.
    /// </summary>
    private static List<Risk> LinksIn(Reading reading, string folder, bool own)
    {
        var risks = new List<Risk>();
        var stack = new Stack<(string Folder, int Depth)>();
        stack.Push((folder, 0));
        while (stack.Count > 0)
        {
            reading.Cancellation.ThrowIfCancellationRequested();
            var (at, depth) = stack.Pop();
            if (RepositoryFiles.Entries(at, reading.Root) is not { } entries)
            {
                // L1 (the review's ninth pass): a folder that cannot be listed is not taken for one without links; the
                // hooks folder at the top is left to HooksIn, which sets its hooks aside (M1).
                if (depth != 1 || !Path.GetFileName(at).Equals("hooks", StringComparison.OrdinalIgnoreCase))
                {
                    reading.Fail(GitTrust.NotListed(reading.Shown(at)));
                }

                continue;
            }

            foreach (var (entry, isFolder, attributes) in entries)
            {
                var path = Path.Combine(at, entry);
                if (RepositoryFiles.InCloud(attributes))
                {
                    reading.Cloud(path, own);
                    risks.Add(new Risk(GitTrust.RiskKind.NotReadPlace, GitTrust.InTheCloud(reading.Shown(path))));
                }
                else if (attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    risks.Add(reading.Link(path));
                }
                else if (isFolder && !(depth == 0 && entry.Equals("modules", StringComparison.OrdinalIgnoreCase)))
                {
                    if (depth + 1 > GitTrust.TreeDeep)
                    {
                        risks.Add(new Risk(GitTrust.RiskKind.TooDeep, GitTrust.TooDeep));
                    }
                    else
                    {
                        stack.Push((path, depth + 1));
                    }
                }
            }
        }

        return risks;
    }

    /// <summary>
    /// The repositories under the folder git keeps the submodules' in (<c>.git/modules</c>), also one that has no
    /// work tree now: a folder with a <c>config</c> and a <c>HEAD</c> file is one, and below it only its own
    /// <c>modules</c> folder is looked into. A link to another folder is not followed. The folders are followed
    /// <see cref="GitTrust.Deep"/> levels down and no further (a submodule's name with slashes is as many folders, and
    /// a repository's own <c>modules</c> folder one more); a folder at that depth that holds folders still is given
    /// in <c>TooDeep</c>, so that it is named and never taken as holding nothing; a folder only in the cloud (the eighth
    /// pass, N4) is not looked into and is given in <c>Cloud</c>; a folder that cannot be listed (the ninth pass, L1) is
    /// given in <c>NotListed</c>, never taken for one that holds nothing. Read through <see cref="RepositoryFiles"/>,
    /// from <paramref name="root"/>.
    /// </summary>
    public static (IReadOnlyList<string> Found, IReadOnlyList<string> TooDeep, IReadOnlyList<string> Cloud, IReadOnlyList<string> NotListed) ModuleFolders(string modules, string root)
    {
        var found = new List<string>();
        var tooDeep = new List<string>();
        var cloud = new List<string>();
        var notListed = new List<string>();
        void Look(string folder, int depth)
        {
            if (RepositoryFiles.Entries(folder, root) is not { } entries)
            {
                notListed.Add(Path.GetFullPath(folder));
                return;
            }

            var inside = entries.Where(entry => entry.IsFolder).OrderBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase).ToList();
            if (depth > GitTrust.Deep)
            {
                if (inside.Count > 0)
                {
                    tooDeep.Add(Path.GetFullPath(folder));
                }

                return;
            }

            foreach (var (name, _, attributes) in inside)
            {
                var one = Path.Combine(folder, name);
                if (RepositoryFiles.InCloud(attributes))
                {
                    cloud.Add(Path.GetFullPath(one));
                    continue;
                }

                if (attributes.HasFlag(FileAttributes.ReparsePoint))
                {
                    continue;
                }

                if (RepositoryFiles.Attributes(Path.Combine(one, "config"), root) is not null && RepositoryFiles.Attributes(Path.Combine(one, "HEAD"), root) is not null)
                {
                    found.Add(Path.GetFullPath(one));
                    if (RepositoryFiles.Attributes(Path.Combine(one, "modules"), root) is not null)
                    {
                        Look(Path.Combine(one, "modules"), depth + 1);
                    }
                }
                else
                {
                    Look(one, depth + 1);
                }
            }
        }

        if (RepositoryFiles.Attributes(modules, root) is { } kind && kind.HasFlag(FileAttributes.Directory))
        {
            Look(modules, 1);
        }

        return (found, tooDeep, cloud, notListed);
    }

    /// <summary>The names of a folder's files, in order; none when there is no such folder; a folder that cannot be listed the scan's problem (L1 of the ninth pass), and none.</summary>
    private static List<string> FileNames(Reading reading, string folder)
    {
        if (RepositoryFiles.Entries(folder, reading.Root) is not { } entries)
        {
            reading.Fail(GitTrust.NotListed(reading.Shown(folder)));
            return [];
        }

        return [.. entries.Where(entry => !entry.IsFolder).Select(entry => entry.Name).Order(StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>
    /// M1 of the review's eleventh pass: whether a piece of a program setting's value (<see cref="GitTrust.Pieces"/>),
    /// taken from the folder git runs the program in (<paramref name="start"/>), names an entry of the work tree that is
    /// there (or that axGIT cannot read), or a place on a drive axGIT cannot follow to its end (a short name, a trailing
    /// dot, a link on the way: <see cref="RepositoryFiles.FullPath"/>, <see cref="RepositoryFiles.Place"/>). Such a
    /// program may run what a switch or a pull brings, whatever the shell makes of the rest of its value, so it is set to
    /// nothing on the changing commands (<see cref="TrustScan.InTree"/>). A piece that is no path on a drive (an address,
    /// a stream) does not.
    /// </summary>
    private static bool NamesTheWorkTree(Reading reading, string piece, string start)
    {
        if (RepositoryFiles.FullPath(piece, start) is not { } path)
        {
            return true;
        }

        // A colon after the drive's: an address (host:22) or a stream, no entry of a folder.
        if (path.IndexOf(':', 2) >= 0)
        {
            return false;
        }

        var onADrive = path.Length >= 3 && char.IsAsciiLetter(path[0]) && path[1] == ':' && path[2] == Path.DirectorySeparatorChar;
        if (onADrive && RepositoryFiles.Place(path, reading.Root) is null)
        {
            return true;
        }

        return reading.InWorkTree(path) && !RepositoryFiles.Look(path, reading.Root).Missing;
    }

    /// <summary>
    /// A path of a setting as git reads it, as it is (the sixth pass, M1: untrimmed; <see cref="GitTrust.IsReadablePath"/>
    /// says first whether it can be): a relative one from <paramref name="start"/>; null for one that is no path here,
    /// and since the eleventh pass (H1) for one Windows would read under other names than those written (a short
    /// name with a tilde, a trailing dot or space: <see cref="RepositoryFiles.FullPath"/>). <paramref name="byGit"/>:
    /// git opens it itself (an include, a hooks folder, a submodule's work tree); otherwise it is a word of a command
    /// the shell of Git for Windows runs, where <c>/c/work</c> is the drive's form. Worked out from the text alone. Until
    /// the eleventh pass (H2) <c>~/</c> was taken for the user's folder, which need not be git's HOME; <c>~</c> is now
    /// never resolved.
    /// </summary>
    private static string? Resolve(string value, string start, bool byGit)
    {
        // The shell's own form of a drive, /c/work.
        var path = !byGit && GitTrust.FormOfWord(value) == GitTrust.WordForm.ShellDrive ? $"{value[1]}:{value[2..]}" : value;
        return RepositoryFiles.FullPath(path, start);
    }

    /// <summary>
    /// The folder <c>GIT_DIR</c> names for the parser's runs: one that never exists (inside the hooks folder of
    /// axKit's own, which is emptied before every use), so that git looks for no repository at all.
    /// </summary>
    private static string NoRepository => Path.Combine(GitTrust.NoHooksFolder, "no-repository");

    /// <summary>The settings git's parser gave for a file's content, by the file's full path, with the SHA-256 of that content; at most <see cref="ParsedKept"/> files.</summary>
    private static readonly Dictionary<string, (string Hash, IReadOnlyList<FileSetting> Settings)> Parsed = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>How many files' settings are kept between checks; past that, all are let go.</summary>
    private const int ParsedKept = 4096;

    /// <summary>The largest settings file whose settings are kept between checks.</summary>
    private const long ParsedLargest = 1024 * 1024;

    /// <summary>
    /// One settings file through git's parser (<see cref="GitTrust.ParserArguments"/>), with no repository; null when
    /// git could not read it, or when it lies in a place axGIT does not read (git would read it there). A file whose
    /// content is the same as at an earlier check (its SHA-256, read now) is not given to git again: the parser
    /// reads that one file and nothing else, so the same content gives the same settings (the review's fifth pass:
    /// the check before every changing command, P3, read every submodule's settings anew, about 1.9 seconds for 50).
    /// </summary>
    private static async Task<IReadOnlyList<FileSetting>?> ParseAsync(Reading reading, string file)
    {
        // N4 (the eighth pass): git would fetch a file only in the cloud; never given to it.
        if (RepositoryFiles.Place(file, reading.Root) is not { } full || RepositoryFiles.InCloudOnTheWay(full, reading.Root))
        {
            return null;
        }

        var hash = RepositoryFiles.Bytes(full, reading.Root, ParsedLargest) is { } bytes ? Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)) : null;
        lock (Parsed)
        {
            if (hash is not null && Parsed.TryGetValue(full, out var kept) && kept.Hash == hash)
            {
                return kept.Settings;
            }
        }

        var arguments = GitTrust.ParserArguments(full);
        lock (RecordGate)
        {
            Record?.Add(GitRunner.Command(null, null, arguments));
        }

        var environment = new Dictionary<string, string>(reading.Environment ?? new Dictionary<string, string>()) { ["GIT_DIR"] = NoRepository };
        var result = await GitRunner.RunAsync(null, arguments, GitRunner.Short, reading.Cancellation, environment: environment);
        if (!result.Ok || result.OutputHeldOpen)
        {
            return null;
        }

        var settings = GitTrust.ParseSettings(result.Output);
        // Kept only when the content git read is the content hashed: read again after the parse, the same.
        if (hash is not null && RepositoryFiles.Bytes(full, reading.Root, ParsedLargest) is { } after && Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(after)) == hash)
        {
            lock (Parsed)
            {
                if (Parsed.Count >= ParsedKept)
                {
                    Parsed.Clear();
                }

                Parsed[full] = (hash, settings);
            }
        }

        return settings;
    }
}
