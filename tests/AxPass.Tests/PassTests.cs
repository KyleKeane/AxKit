using System.Text.Json.Nodes;
using AxKit.Core;
using AxPass.Core;

namespace AxPass.Tests;

/// <summary>The tool's output read into groups, entries and fields, as KeePassXC 2.8.0 printed it on a test database (docs/axPass/kdbx-notes.md section 8).</summary>
public class PassTests
{
    private const string Listing = "Top entry\r\nCafé, ünïcode\r\nEmail/\r\nEmail/Gmail\r\nEmail/Work/\r\nEmail/Work/[empty]\r\nRecycle Bin/\r\nRecycle Bin/Old\r\n";

    private const string Show = "Title: Gmail\r\nUserName: sam\r\nPassword: PROTECTED\r\nURL: https://mail.example.com\r\nNotes: line one\r\nline two: with a colon\r\nUuid: {6095b140-e977-4884-bcea-35d49c7adfaa}\r\nTags: \r\n";

    [Fact]
    public void ReadsTheGroupsAndEntries()
    {
        var tree = PassTree.Parse(Listing);
        Assert.Equal(["Email", "Recycle Bin", "Top entry", "Café, ünïcode"], tree.Level(string.Empty).Select(node => node.Name));
        Assert.Equal(["Work", "Gmail"], tree.Level("Email").Select(node => node.Name));
        Assert.Empty(tree.Level("Email/Work"));
        Assert.True(tree.HasGroup("Email/Work"));
        Assert.True(tree.HasEntry("Email/Gmail"));
        Assert.Equal(2, tree.CountIn("Email"));
        var gmail = tree.Nodes.Single(node => node.Name == "Gmail");
        Assert.Equal("Email", gmail.Group);
        Assert.False(gmail.IsGroup);
    }

    [Fact]
    public void TheRecycleBinComesLastAtTheTop()
    {
        var tree = PassTree.Parse("Recycle Bin/\r\nRecycle Bin/[empty]\r\nBanking/\r\nBanking/[empty]\r\n");
        Assert.Equal(["Banking", "Recycle Bin"], tree.Level(string.Empty, "Recycle Bin").Select(node => node.Name));
        // A group of that name that is not known to be the bin stands where the database has it.
        Assert.Equal(["Recycle Bin", "Banking"], tree.Level(string.Empty).Select(node => node.Name));
        Assert.True(PassBin.Holds("Recycle Bin", "Recycle Bin/Old"));
        Assert.True(PassBin.Holds("Recycle Bin", "Recycle Bin"));
        Assert.False(PassBin.Holds("Recycle Bin", "Recycle Bins/Old"));
        Assert.False(PassBin.Holds(null, "Recycle Bin/Old"));
    }

    // ---- The Recycle Bin as far as the tool's output says (PW-6.4) ----

    private const string InfoOn = "UUID: {66123e79-c63b-417e-998d-e7e2fc34eaf3}\r\nName: \r\nCipher: AES 256-bit\r\nRecycle bin is enabled.\r\nLocation: t.kdbx\r\nNumber of groups: 1\r\n";

    [Fact]
    public void TheBinIsKnownOnlyByWhatTheToolSaysAndWhatWasSeen()
    {
        Assert.True(PassBin.IsOn(InfoOn));
        // Another line in its place (the bin off, or a tool that words it otherwise): not known to be on.
        Assert.False(PassBin.IsOn(InfoOn.Replace("Recycle bin is enabled.", "Recycle bin is not enabled.")));
        Assert.False(PassBin.IsOn("Note: Recycle bin is enabled. Really\r\n"));
        Assert.False(PassBin.IsOn(string.Empty));

        var withBin = PassTree.Parse(Listing);
        var without = PassTree.Parse("Top entry\r\nEmail/\r\nEmail/Gmail\r\nPapierkorb/\r\nPapierkorb/Old\r\n");
        // A group of the tool's own name for the bin is a group like any other until a deleted entry is seen to
        // arrive in it (otherwise, with the real bin under another name beside it, an entry in the real bin would
        // be deleted for good without the question).
        Assert.Null(PassBin.Known(withBin, seen: null));
        Assert.Null(PassBin.Known(without, seen: null));
        // A deleted entry was seen to arrive in a group: that group, while it is there.
        Assert.Equal("Papierkorb", PassBin.Known(without, seen: "Papierkorb"));
        Assert.Equal("Recycle Bin", PassBin.Known(withBin, seen: "Recycle Bin"));
        Assert.Null(PassBin.Known(withBin, seen: "Papierkorb"));

        // The case itself: the real bin is Papierkorb, beside a group called Recycle Bin, and nothing was seen
        // yet. An entry in the real bin is not said to go to a bin: the delete asks first.
        var both = PassTree.Parse("Recycle Bin/\r\nRecycle Bin/Notes\r\nPapierkorb/\r\nPapierkorb/Old\r\n");
        var old = both.Nodes.Single(node => node.Path == "Papierkorb/Old");
        Assert.Equal(DeleteFate.NotKnown, PassBin.Fate(true, PassBin.Known(both, seen: null), old));
    }

    [Fact]
    public void WhatADeleteDoesIsSaidOnlyWhereItIsKnown()
    {
        var top = PassTree.NodeOf("Top entry", isGroup: false);
        var gmail = PassTree.NodeOf("Email/Gmail", isGroup: false);
        var email = PassTree.NodeOf("Email", isGroup: true);
        var old = PassTree.NodeOf("Recycle Bin/Old", isGroup: false);

        // The bin known: to the bin outside it, for good inside it.
        Assert.Equal(DeleteFate.Recycled, PassBin.Fate(true, "Recycle Bin", gmail));
        Assert.Equal(DeleteFate.Recycled, PassBin.Fate(true, "Recycle Bin", email));
        Assert.Equal(DeleteFate.ForGood, PassBin.Fate(true, "Recycle Bin", old));
        // On, and not known which group: an entry at the top cannot be in the bin; anything else may be.
        Assert.Equal(DeleteFate.Recycled, PassBin.Fate(true, null, top));
        Assert.Equal(DeleteFate.NotKnown, PassBin.Fate(true, null, gmail));
        Assert.Equal(DeleteFate.NotKnown, PassBin.Fate(true, null, email));
        // Not known to be on: nothing is known.
        Assert.Equal(DeleteFate.NotKnown, PassBin.Fate(false, null, top));
        // A bin seen once counts no more when the tool no longer says it is on.
        Assert.Equal(DeleteFate.NotKnown, PassBin.Fate(false, "Recycle Bin", gmail));
        Assert.Equal(DeleteFate.NotKnown, PassBin.Fate(false, "Recycle Bin", old));

        var (title, text) = PassBin.Question(true, [gmail]);
        Assert.Equal("Delete Gmail?", title);
        Assert.Equal("This database has a Recycle Bin, but KeePassXC's tool does not say which group it is. If Gmail is in it already, it is deleted for good, and nothing brings it back.", text);
        (title, text) = PassBin.Question(false, [email], "2 items");
        Assert.Equal("Delete the group Email?", title);
        Assert.Equal("KeePassXC's tool does not say that this database has a Recycle Bin. It may be deleted for good, and nothing brings it back then. The group holds 2 items, which go with it.", text);
        (title, text) = PassBin.Question(false, [top, gmail]);
        Assert.Equal("Delete 2 entries?", title);
        Assert.Equal("KeePassXC's tool does not say that this database has a Recycle Bin. They may be deleted for good, and nothing brings them back then.\nTop entry\nGmail", text);
    }

    [Fact]
    public void WhatBecameOfADeletedEntryIsReadFromTheListingsBeforeAndAfter()
    {
        var before = PassTree.Parse("Top entry\r\nEmail/\r\nEmail/Gmail\r\nEmail/Old\r\nRecycle Bin/\r\nRecycle Bin/Old\r\n");
        var gmail = before.Nodes.Single(node => node.Name == "Gmail");
        var old = before.Nodes.Single(node => node.Path == "Email/Old");

        // Moved, and the one of its name in the bin: Ctrl+Z can bring it back.
        var moved = PassTree.Parse("Top entry\r\nEmail/\r\nEmail/Old\r\nRecycle Bin/\r\nRecycle Bin/Old\r\nRecycle Bin/Gmail\r\n");
        Assert.Equal([new Removed(gmail, "Recycle Bin", Sole: true)], PassBin.Outcome(before, moved, [gmail]));
        // Moved beside an older entry of its name: two lines of one path, and the tool reaches only the first.
        var twin = PassTree.Parse("Top entry\r\nEmail/\r\nEmail/Gmail\r\nRecycle Bin/\r\nRecycle Bin/Old\r\nRecycle Bin/Old\r\n");
        Assert.Equal(2, twin.Count("Recycle Bin/Old", isGroup: false));
        Assert.Equal([new Removed(old, "Recycle Bin", Sole: false)], PassBin.Outcome(before, twin, [old]));
        // In no group afterwards: deleted for good (the bin off, or it was in the bin).
        var gone = PassTree.Parse("Top entry\r\nEmail/\r\nEmail/Old\r\nRecycle Bin/\r\nRecycle Bin/Old\r\n");
        Assert.Equal([new Removed(gmail, null, Sole: false)], PassBin.Outcome(before, gone, [gmail]));
        // A bin under another name is found the same way: by what arrived in it.
        var other = PassTree.Parse("Top entry\r\nEmail/\r\nEmail/Old\r\nRecycle Bin/\r\nRecycle Bin/Old\r\nPapierkorb/\r\nPapierkorb/Gmail\r\n");
        Assert.Equal("Papierkorb", PassBin.MovedTo(before, other, gmail));
        // A group with a group of its own name inside: the nearest to the top is where it went.
        var nested = PassTree.Parse("A/\r\nA/A/\r\nA/A/[empty]\r\n");
        var after = PassTree.Parse("Recycle Bin/\r\nRecycle Bin/A/\r\nRecycle Bin/A/A/\r\nRecycle Bin/A/A/[empty]\r\n");
        Assert.Equal("Recycle Bin", PassBin.MovedTo(nested, after, nested.Nodes.First()));
    }

    /// <summary>
    /// A group is taken for the Recycle Bin only when it is the one group that gained what was removed. Here another
    /// group of the entry's name gained one at the same time (KeePassXC's own window, a sync); otherwise the first
    /// group that gained the name would be taken.
    /// </summary>
    [Fact]
    public void A_group_is_the_bin_only_when_it_alone_gained_what_was_removed()
    {
        var before = PassTree.Parse("Email/\r\nEmail/Gmail\r\nArchive/\r\nRecycle Bin/\r\nRecycle Bin/Old\r\n");
        var gmail = before.Nodes.Single(node => node.Name == "Gmail");
        var moved = PassTree.Parse("Email/\r\nArchive/\r\nRecycle Bin/\r\nRecycle Bin/Old\r\nRecycle Bin/Gmail\r\n");
        Assert.Equal("Recycle Bin", PassBin.SeenBin(before, moved, [gmail]));
        var two = PassTree.Parse("Email/\r\nArchive/\r\nArchive/Gmail\r\nRecycle Bin/\r\nRecycle Bin/Old\r\nRecycle Bin/Gmail\r\n");
        Assert.Null(PassBin.SeenBin(before, two, [gmail]));
        var gone = PassTree.Parse("Email/\r\nArchive/\r\nRecycle Bin/\r\nRecycle Bin/Old\r\n");
        Assert.Null(PassBin.SeenBin(before, gone, [gmail]));
    }

    /// <summary>A dropped unlock says the window was locked only when a lock came since it was asked and no later unlock was asked.</summary>
    [Fact]
    public void A_dropped_unlock_says_it_was_locked_only_when_it_was()
    {
        // A second Unlock pressed while the tool was slow: no lock, a later unlock asked.
        Assert.False(PassLocks.DroppedByLock(askedThen: 1, askedNow: 2, locksThen: 0, locksNow: 0));
        // Windows locked while the tool answered, nothing asked since.
        Assert.True(PassLocks.DroppedByLock(askedThen: 1, askedNow: 1, locksThen: 0, locksNow: 1));
        // Locked, and unlocked again since: the later unlock speaks for itself.
        Assert.False(PassLocks.DroppedByLock(askedThen: 1, askedNow: 2, locksThen: 0, locksNow: 1));
    }

    [Fact]
    public void TheSentenceAfterADeleteSaysWhatTheListingShows()
    {
        var gmail = PassTree.NodeOf("Email/Gmail", isGroup: false);
        var bank = PassTree.NodeOf("Bank", isGroup: false);
        var work = PassTree.NodeOf("Work", isGroup: true);
        const string undo = "Ctrl+Z";

        Assert.Equal("Moved Gmail to the Recycle Bin; Ctrl+Z brings it back", PassBin.Said([new Removed(gmail, "Recycle Bin", true)], 1, false, undo));
        Assert.Equal("Moved Gmail to the Recycle Bin, the group Papierkorb; Ctrl+Z brings it back", PassBin.Said([new Removed(gmail, "Papierkorb", true)], 1, false, undo));
        Assert.Equal("Moved Gmail to the Recycle Bin. Ctrl+Z cannot bring it back: another entry there is called Gmail, and only KeePassXC's own window tells them apart",
            PassBin.Said([new Removed(gmail, "Recycle Bin", false)], 1, false, undo));
        Assert.Equal("Moved Work to the Recycle Bin", PassBin.Said([new Removed(work, "Recycle Bin", true)], 1, false, undo));
        // Asked for in the Recycle Bin, for good is what was asked; anywhere else it is said as what it is.
        Assert.Equal("Deleted Gmail", PassBin.Said([new Removed(gmail, null, false)], 1, true, undo));
        Assert.Equal("Deleted Gmail for good: it went to no Recycle Bin", PassBin.Said([new Removed(gmail, null, false)], 1, false, undo));

        Assert.Equal("Moved 2 entries to the Recycle Bin; Ctrl+Z brings them back",
            PassBin.Said([new Removed(gmail, "Recycle Bin", true), new Removed(bank, "Recycle Bin", true)], 2, false, undo));
        // The tool refused the third: what was moved until then.
        Assert.Equal("Moved 2 of 3 entries to the Recycle Bin; Ctrl+Z brings them back",
            PassBin.Said([new Removed(gmail, "Recycle Bin", true), new Removed(bank, "Recycle Bin", true)], 3, false, undo));
        Assert.Equal("Deleted 2 entries for good", PassBin.Said([new Removed(gmail, null, false), new Removed(bank, null, false)], 2, false, undo));
        Assert.Equal("Moved 1 entry to the Recycle Bin, deleted 1 entry for good; Ctrl+Z brings the moved ones back",
            PassBin.Said([new Removed(gmail, "Recycle Bin", true), new Removed(bank, null, false)], 2, false, undo));
        Assert.Equal("Moved 2 entries to the Recycle Bin; Ctrl+Z brings 1 of the moved ones back, the others share a name with another entry there",
            PassBin.Said([new Removed(gmail, "Recycle Bin", true), new Removed(bank, "Recycle Bin", false)], 2, false, undo));
        Assert.Equal("Moved 2 entries to the Recycle Bin. Ctrl+Z cannot bring them back: each shares its name with another entry there",
            PassBin.Said([new Removed(gmail, "Recycle Bin", false), new Removed(bank, "Recycle Bin", false)], 2, false, undo));

        Assert.Equal("Moved Gmail to the Recycle Bin", PassBin.StepSaid([new Removed(gmail, "Recycle Bin", true)]));
        Assert.Equal("Moved 2 entries to the Recycle Bin", PassBin.StepSaid([new Removed(gmail, "Recycle Bin", true), new Removed(bank, "Recycle Bin", true)]));
    }

    /// <summary>
    /// A run ended at its time limit failed, with nothing of what it had printed; one the tool finished is its own
    /// (otherwise every run past the limit would be taken as ended, also one that had done its change).
    /// </summary>
    [Fact]
    public void ARunEndedAtItsLimitFailedAndOneTheToolFinishedIsItsOwn()
    {
        var stopped = KeePassCli.Result(new ProcessResult(-1, "Email/\r\nEmail/Gm", string.Empty, TimedOut: true, Finished: false));
        Assert.False(stopped.Succeeded);
        Assert.Equal(string.Empty, stopped.Output);
        Assert.Contains("60 seconds", stopped.Why);
        var finished = KeePassCli.Result(new ProcessResult(0, "Email/\r\n", string.Empty, TimedOut: true, Finished: true));
        Assert.True(finished.Succeeded);
        Assert.Equal("Email/\r\n", finished.Output);
    }

    [Fact]
    public void ReadsAnEntryWithoutItsPassword()
    {
        var entry = EntryFields.Parse(Show);
        Assert.Equal(["Title", "UserName", "Password", "URL", "Notes"], entry.Fields.Select(field => field.Title));
        Assert.Equal("Gmail", entry.Title);
        Assert.Equal(FieldTypes.UserName, entry.Fields[1].Type);
        Assert.Equal(FieldTypes.Password, entry.Fields[2].Type);
        Assert.Equal(string.Empty, FieldTypes.TextOf(entry.Fields[2].Value));
        Assert.Equal("hidden", FieldTypes.Spoken(entry.Fields[2]));
        Assert.Equal("line one\nline two: with a colon", FieldTypes.TextOf(entry.Fields[4].Value));
    }

    [Fact]
    public void AChangeBecomesTheToolsOptions()
    {
        var before = EntryFields.Parse(Show);
        var after = before.WithValue(1, JsonValue.Create("sam2")).WithValue(3, JsonValue.Create(string.Empty));
        Assert.Equal(["-u", "sam2", "--url", ""], EntryFields.EditOptions(before, after));
        Assert.Empty(EntryFields.EditOptions(before, before));
        Assert.Equal(["-t", "Gmail personal"], EntryFields.EditOptions(before, before.WithTitle("Gmail personal")));
    }

    /// <summary>
    /// PW-6.1: KeePassXC's tool takes an option with an empty value as not given (asked of the tool, 2.8.0,
    /// 2026-11-21: alone it answers "Not changing any field", beside another change it drops it without a word), so a
    /// field that would lose its value is named before the tool is started, in axPass's own words.
    /// </summary>
    [Fact]
    public void AFieldThatWouldBeEmptiedIsNamedBeforeTheToolIsAsked()
    {
        var before = EntryFields.Parse(Show);
        var urlGone = before.WithValue(3, JsonValue.Create(string.Empty));
        Assert.Equal([EntryFields.Url], EntryFields.Emptied(before, urlGone));
        Assert.Equal("URL cannot be emptied here: KeePassXC's tool takes an empty value as no change. Empty it in KeePassXC's own window",
            EntryFields.CannotEmpty(EntryFields.Emptied(before, urlGone)));

        // Beside another change the emptied field is still named: the tool would drop it without a word.
        var both = urlGone.WithValue(1, JsonValue.Create(string.Empty));
        Assert.Equal([EntryFields.UserName, EntryFields.Url], EntryFields.Emptied(before, both));
        Assert.StartsWith("UserName and URL cannot be emptied here", EntryFields.CannotEmpty(EntryFields.Emptied(before, both)));
        Assert.EndsWith("Empty them in KeePassXC's own window", EntryFields.CannotEmpty(EntryFields.Emptied(before, both)));

        // A value changed, or written into an empty field, is no emptying; the way back from the second is.
        Assert.Empty(EntryFields.Emptied(before, before.WithValue(3, JsonValue.Create("https://example.org"))));
        Assert.Empty(EntryFields.Emptied(urlGone, before));
        Assert.Equal([EntryFields.Url], EntryFields.Emptied(before, urlGone));
        Assert.Empty(EntryFields.Emptied(before, before));
    }

    [Theory]
    [InlineData("Gmail", null)]
    [InlineData("a/b", "A name cannot hold a slash: KeePassXC's tool reads it as a group")]
    [InlineData("  ", "Type a name")]
    public void ASlashIsRefused(string name, string? why) => Assert.Equal(why, PassTree.RefusedName(name));

    [Fact]
    public void TheArgumentsPutTheDatabaseAfterTheOptions()
    {
        Assert.Equal(["edit", "-q", "-u", "x", "db.kdbx", "/Email/Gmail"], KeePassCli.On("edit", "db.kdbx", ["-u", "x"], "Email/Gmail"));
        Assert.Equal("Email/Gmail", PassTree.Join("Email", "Gmail"));
        Assert.Equal("Gmail", PassTree.Join(string.Empty, "Gmail"));
    }

    /// <summary>
    /// The paths as the tool gets them (kdbx-notes 8): every one from the top, the root's slash in front, so that a
    /// bare title never reaches an entry of that title in some group; the root itself, a move's destination, as it
    /// is; and an option's value (a new title) untouched, since it is no path.
    /// </summary>
    [Fact]
    public void Every_path_reaches_the_tool_from_the_top()
    {
        Assert.Equal("/Bank one", KeePassCli.AsPath("Bank one"));
        Assert.Equal("/Email/Bank one", KeePassCli.AsPath("Email/Bank one"));
        Assert.Equal("/Recycle Bin/Bank one", KeePassCli.AsPath(PassTree.Join(KeePassCliTexts.RecycleBin, "Bank one")));
        Assert.Equal(KeePassCliTexts.Root, KeePassCli.AsPath(KeePassCliTexts.Root));
        Assert.Equal("/--key-file=x", KeePassCli.AsPath("--key-file=x"));
        Assert.Equal(["edit", "-q", "-t", "Bank two", "db.kdbx", "/Bank one"], KeePassCli.On(KeePassCliTexts.Edit, "db.kdbx", [KeePassCliTexts.TitleOption, "Bank two"], "Bank one"));
        Assert.Equal(["add", "-q", "db.kdbx", "/Bank one"], KeePassCli.On(KeePassCliTexts.Add, "db.kdbx", [], "Bank one"));
        Assert.Equal(["mkdir", "-q", "db.kdbx", "/Email/Old"], KeePassCli.On(KeePassCliTexts.MakeGroup, "db.kdbx", [], "Email/Old"));
        Assert.Equal(["rm", "-q", "db.kdbx", "/Bank one"], KeePassCli.On(KeePassCliTexts.Remove, "db.kdbx", null, "Bank one"));
        // The database's path is no path in the database: as it is.
        Assert.Equal(["ls", "-q", "-R", "-f", "db.kdbx"], KeePassCli.On(KeePassCliTexts.List, "db.kdbx", KeePassCliTexts.ListOptions));
    }

    // ---- Two or more entries of one name in one group (PW-6.8) ----

    [Fact]
    public void Entries_of_one_name_in_one_group_are_one_row_and_count_as_many()
    {
        var tree = PassTree.Parse("Bank one\r\nBank one\r\nSolo\r\nEmail/\r\nEmail/Gmail\r\nEmail/Gmail\r\nEmail/Gmail\r\nEmail/Work\r\nRecycle Bin/\r\nRecycle Bin/Old\r\nRecycle Bin/Old\r\n");
        // At the top: two lines of one path, one node.
        Assert.Equal(["Email", "Recycle Bin", "Bank one", "Solo"], tree.Level(string.Empty).Select(node => node.Name));
        Assert.Equal(2, tree.Count("Bank one", isGroup: false));
        Assert.Equal(1, tree.Count("Solo", isGroup: false));
        // In a group: three of one name.
        Assert.Equal(["Gmail", "Work"], tree.Level("Email").Select(node => node.Name));
        Assert.Equal(3, tree.Count("Email/Gmail", isGroup: false));
        // The counts are the listing's lines: the top holds two groups and three entries, Email four entries.
        Assert.Equal(5, tree.CountIn(string.Empty));
        Assert.Equal(4, tree.CountIn("Email"));
        Assert.Equal(2, tree.CountIn("Recycle Bin"));
        Assert.True(PassTwins.Are(tree.Count("Email/Gmail", isGroup: false)));
        Assert.False(PassTwins.Are(tree.Count("Email/Work", isGroup: false)));
        Assert.False(PassTwins.Are(tree.Count("Email/None", isGroup: false)));
    }

    [Fact]
    public void A_row_of_two_entries_says_so_and_why_nothing_of_them_is_shown()
    {
        Assert.Equal("Bank one, 2 entries of this name", PassTwins.RowText("Bank one", 2));
        Assert.Equal("Gmail, 3 entries of this name", PassTwins.RowText("Gmail", 3));
        Assert.Equal("Two entries are named Bank one in this group. KeePassXC's tool reaches only the first, so axPass shows and changes neither. Rename one of them in KeePassXC, then press F5.",
            PassTwins.Detail("Bank one", 2, "F5"));
        Assert.Equal("Three entries are named Gmail in this group. KeePassXC's tool reaches only the first, so axPass shows and changes none of them. Rename one of them in KeePassXC, then press F5.",
            PassTwins.Detail("Gmail", 3, "F5"));
        Assert.Equal("Not done: two entries are named Bank one here. Rename one in KeePassXC, then press F5.", PassTwins.Refused("Bank one", 2, "F5"));
        Assert.Equal("Not done: nine entries are named Gmail here. Rename one in KeePassXC, then press F5.", PassTwins.Refused("Gmail", 9, "F5"));
        Assert.Equal("Not done: 10 entries are named Gmail here. Rename one in KeePassXC, then press F5.", PassTwins.Refused("Gmail", 10, "F5"));
        Assert.StartsWith("12 entries are named Gmail", PassTwins.Detail("Gmail", 12, "F5"));
        Assert.Equal("Not undone: Renamed Bank one. Two entries are named Bank one there now, and KeePassXC's tool reaches only the first of them",
            PassTwins.NotUndone("Renamed Bank one", "Bank one", 2));
        Assert.Equal(["two", "three", "four", "five", "six", "seven", "eight", "nine", "10"], Enumerable.Range(2, 9).Select(PassTwins.Number));
        Assert.Equal("Not undone: Moved Bank one to Other. There is an entry called Bank one in Email, Old already", PassTwins.NotMovedBack("Moved Bank one to Other", "Bank one", "Email/Old"));
        Assert.Equal("Not undone: Moved Bank one to the Recycle Bin. There is an entry called Bank one at the top of the database already", PassTwins.NotMovedBack("Moved Bank one to the Recycle Bin", "Bank one", string.Empty));
    }

    // ---- Two or more groups of one name in one group (PW-6.9) ----

    /// <summary>
    /// The listing of two groups of one name, as KeePassXC 2.8.0 printed it after a merge and after two deletes of
    /// groups of one name (kdbx-notes 8): each group's line, then what it holds, then the other's line and what it holds.
    /// </summary>
    private const string TwinGroups =
        "Outer/\r\nOuter/Bank/\r\nOuter/Bank/Same\r\nOuter/Bank/OnlyM\r\nOuter/Bank/SubM/\r\nOuter/Bank/SubM/[empty]\r\n"
        + "Outer/Bank/\r\nOuter/Bank/Same\r\nOuter/Bank/OnlyN\r\nOuter/Bank/SubN/\r\nOuter/Bank/SubN/[empty]\r\n"
        + "Outer/Solo\r\n"
        + "Bank/\r\nBank/Same\r\nBank/OnlyM\r\nBank/\r\nBank/Same\r\nBank/OnlyN\r\n"
        + "Recycle Bin/\r\nRecycle Bin/Old/\r\nRecycle Bin/Old/First\r\nRecycle Bin/Old/\r\nRecycle Bin/Old/Second\r\nRecycle Bin/Old/\r\nRecycle Bin/Old/[empty]\r\n";

    [Fact]
    public void Groups_of_one_name_in_one_group_are_one_row_counted_as_they_are_and_nothing_in_them_is_reached()
    {
        var tree = PassTree.Parse(TwinGroups);
        // At the top and in a group: one node each, counted by the listing's lines.
        Assert.Equal(["Outer", "Bank", "Recycle Bin"], tree.Level(string.Empty).Select(node => node.Name));
        Assert.Equal(["Bank", "Solo"], tree.Level("Outer").Select(node => node.Name));
        Assert.Equal(2, tree.Count("Bank", isGroup: true));
        Assert.Equal(2, tree.Count("Outer/Bank", isGroup: true));
        Assert.Equal(3, tree.Count("Recycle Bin/Old", isGroup: true));
        Assert.Equal(1, tree.Count("Outer", isGroup: true));
        // Entries of one title in both are two lines of one path; of different titles, one line each.
        Assert.Equal(2, tree.Count("Bank/Same", isGroup: false));
        Assert.Equal(1, tree.Count("Bank/OnlyN", isGroup: false));

        // In its parent's count each counts as the groups it stands for, as the listing's lines: a removal takes them all.
        Assert.Equal(4, tree.CountIn(string.Empty));
        Assert.Equal(3, tree.CountIn("Outer"));
        Assert.Equal(3, tree.CountIn("Recycle Bin"));

        // The group of two nearest the top, for the group itself and for anything at any depth in it.
        Assert.Equal("Bank", tree.TwinGroupOf("Bank", isGroup: true));
        Assert.Equal("Bank", tree.TwinGroupOf("Bank/OnlyN", isGroup: false));
        Assert.Equal("Bank", tree.TwinGroupOf("Bank/Same", isGroup: false));
        Assert.Equal("Outer/Bank", tree.TwinGroupOf("Outer/Bank", isGroup: true));
        Assert.Equal("Outer/Bank", tree.TwinGroupOf("Outer/Bank/SubN", isGroup: true));
        Assert.Equal("Outer/Bank", tree.TwinGroupOf("Outer/Bank/OnlyM", isGroup: false));
        Assert.Equal("Recycle Bin/Old", tree.TwinGroupOf("Recycle Bin/Old/Second", isGroup: false));
        Assert.Null(tree.TwinGroupOf("Outer", isGroup: true));
        Assert.Null(tree.TwinGroupOf("Outer/Solo", isGroup: false));
        Assert.Null(tree.TwinGroupOf("Recycle Bin", isGroup: true));
        Assert.Null(tree.TwinGroupOf(string.Empty, isGroup: true));
        // An entry named as a group of two beside it is not in it.
        var beside = PassTree.Parse("Bank\r\nBank\r\nBank/\r\nBank/Gmail\r\nBank/\r\nBank/Gmail\r\nSolo/\r\nSolo/Bank\r\n");
        Assert.Null(beside.TwinGroupOf("Bank", isGroup: false));
        Assert.Equal("Bank", beside.TwinGroupOf("Bank", isGroup: true));
        Assert.Null(beside.TwinGroupOf("Solo/Bank", isGroup: false));
        Assert.Equal(["Bank", "Solo", "Bank"], beside.Level(string.Empty).Select(node => node.Name));
        Assert.Equal(2, beside.Count("Bank", isGroup: false));
        Assert.Equal(2, beside.Count("Bank", isGroup: true));
        // The entries of two count two, and so do the groups of two.
        Assert.Equal(5, beside.CountIn(string.Empty));
        // A group of two inside a group of two: the one nearest the top.
        var nested = PassTree.Parse("A/\r\nA/B/\r\nA/B/[empty]\r\nA/B/\r\nA/B/X\r\nA/\r\nA/C\r\n");
        Assert.Equal("A", nested.TwinGroupOf("A/B/X", isGroup: false));
        Assert.Equal("A", nested.TwinGroupOf("A/B", isGroup: true));
    }

    /// <summary>
    /// An entry or group deleted into a group of two of one name (two groups called Recycle Bin, made by a merge; or a
    /// group of two in the bin) is not the one of its name there, even as the one line of its path: the tool cannot
    /// tell the two bins apart, so no way back is kept, the sentence says it cannot be brought back, and the undo of a
    /// new entry or group deletes nothing there (PW-6.9).
    /// </summary>
    [Fact]
    public void Nothing_deleted_into_a_group_of_two_of_one_name_is_taken_for_the_one_of_its_name()
    {
        var before = PassTree.Parse("Email/\r\nEmail/Gmail\r\nEmail/Old/\r\nEmail/Old/[empty]\r\nRecycle Bin/\r\nRecycle Bin/[empty]\r\nRecycle Bin/\r\nRecycle Bin/Notes\r\n");
        var gmail = before.Nodes.Single(node => node.Path == "Email/Gmail");
        var old = before.Nodes.Single(node => node.Path == "Email/Old");
        var after = PassTree.Parse("Email/\r\nRecycle Bin/\r\nRecycle Bin/Gmail\r\nRecycle Bin/Old/\r\nRecycle Bin/Old/[empty]\r\nRecycle Bin/\r\nRecycle Bin/Notes\r\n");
        Assert.Equal(1, after.Count("Recycle Bin/Gmail", isGroup: false));
        var done = PassBin.Outcome(before, after, [gmail, old]);
        Assert.Equal([new Removed(gmail, "Recycle Bin", Sole: false), new Removed(old, "Recycle Bin", Sole: false)], done);
        Assert.Equal("Moved Gmail to the Recycle Bin. Ctrl+Z cannot bring it back: another entry there is called Gmail, and only KeePassXC's own window tells them apart",
            PassBin.Said([done[0]], 1, false, "Ctrl+Z"));

        // One bin: the one of its name, as before.
        var one = PassTree.Parse("Email/\r\nEmail/Gmail\r\nRecycle Bin/\r\nRecycle Bin/[empty]\r\n");
        Assert.True(Assert.Single(PassBin.Outcome(one, PassTree.Parse("Email/\r\nRecycle Bin/\r\nRecycle Bin/Gmail\r\n"), [one.Nodes.Single(node => node.Path == "Email/Gmail")])).Sole);
    }

    [Fact]
    public void A_row_of_two_groups_says_so_and_why_nothing_in_them_is_shown()
    {
        Assert.Equal("Bank, 2 groups of this name", PassTwins.GroupRowText("Bank", 2));
        Assert.Equal("Old, 3 groups of this name", PassTwins.GroupRowText("Old", 3));
        Assert.Equal("Not opened: two groups are named Bank here. Rename one in KeePassXC, then press F5.", PassTwins.NotOpened("Bank", 2, "F5"));
        Assert.Equal("Not opened: three groups are named Old here. Rename one in KeePassXC, then press F5.", PassTwins.NotOpened("Old", 3, "F5"));
        Assert.Equal("Two groups are named Bank in this group. KeePassXC's tool cannot tell them apart, so axPass shows and changes neither, nor anything in them. Rename one of them in KeePassXC, then press F5.",
            PassTwins.GroupDetail("Bank", 2, "F5"));
        Assert.Equal("Three groups are named Old in this group. KeePassXC's tool cannot tell them apart, so axPass shows and changes none of them, nor anything in them. Rename one of them in KeePassXC, then press F5.",
            PassTwins.GroupDetail("Old", 3, "F5"));
        Assert.Equal("Not done: two groups are named Bank here. Rename one in KeePassXC, then press F5.", PassTwins.GroupRefused("Bank", 2, "F5"));
        Assert.Equal("Not done: 10 groups are named Bank here. Rename one in KeePassXC, then press F5.", PassTwins.GroupRefused("Bank", 10, "F5"));
        Assert.Equal("Not undone: Renamed Gmail. Two groups are named Email there now, and KeePassXC's tool cannot tell them apart",
            PassTwins.GroupNotUndone("Renamed Gmail", "Email", 2));
    }

    [Fact]
    public void BackupsGoBesideTheDatabaseAndTheOldestGo()
    {
        using var temp = new TempFolder("axpass-backups");
        var folder = temp.Path;
        var db = Path.Combine(folder, "mine.kdbx");
        File.WriteAllBytes(db, [1, 2, 3]);
        var start = new DateTime(2026, 10, 24, 15, 30, 0);
        for (var i = 0; i < Backups.Keep + 3; i++)
        {
            Backups.Make(db, start.AddMinutes(i));
        }

        var kept = Backups.List(db);
        Assert.Equal(Backups.Keep, kept.Count);
        Assert.Equal(Path.Combine(folder, "mine backups", "mine 2026-10-24 15-52-00.kdbx"), kept[0]);
        Assert.EndsWith("mine 2026-10-24 15-33-00.kdbx", kept[^1]);
        Assert.Equal([1, 2, 3], File.ReadAllBytes(kept[0]));
        Assert.EndsWith(" - 2.kdbx", Backups.Make(db, start.AddMinutes(Backups.Keep + 2)));
        Assert.True(Backups.Changes("edit"));
        Assert.False(Backups.Changes("show"));
    }

    [Fact]
    public void A_new_database_takes_an_old_ones_place_only_once_it_is_made_and_the_old_one_is_kept()
    {
        using var temp = new TempFolder("axpass-new");
        var db = Path.Combine(temp.Path, "mine.kdbx");
        File.WriteAllBytes(db, [1, 2, 3]);
        var now = new DateTime(2026, 12, 31, 9, 0, 0);

        // The tool fails halfway, then does not start at all: the old database is as it was, and nothing half made stays.
        var failed = NewDatabases.Make(db, now, made =>
        {
            Assert.Equal([1, 2, 3], File.ReadAllBytes(db));
            File.WriteAllBytes(made, [9]);
            return new CliResult(1, string.Empty, "no room");
        });
        Assert.False(failed.Succeeded);
        Assert.Throws<IOException>(() => NewDatabases.Make(db, now, _ => throw new IOException("not started")));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(db));
        Assert.Equal([db], Directory.GetFileSystemEntries(temp.Path));

        // It succeeds: the new one is in place, the old one is the backup.
        Assert.True(NewDatabases.Make(db, now, Create).Succeeded);
        Assert.Equal([4, 5], File.ReadAllBytes(db));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(Assert.Single(Backups.List(db))));
        Assert.Equal([db], Directory.GetFiles(temp.Path));

        // A name nothing has: the file alone, no backups.
        var fresh = Path.Combine(temp.Path, "fresh.kdbx");
        Assert.True(NewDatabases.Make(fresh, now, Create).Succeeded);
        Assert.Equal([4, 5], File.ReadAllBytes(fresh));
        Assert.False(Directory.Exists(Backups.FolderFor(fresh)));

        static CliResult Create(string made)
        {
            File.WriteAllBytes(made, [4, 5]);
            return new CliResult(0, string.Empty, string.Empty);
        }
    }

    [Fact]
    public void OnlyKeePassXCsPublisherIsTheTool()
    {
        // A valid signature is not enough, the signer must be KeePassXC's publisher.
        Assert.True(KeePassCli.IsPublisher("DroidMonkey Apps, LLC"));
        Assert.True(KeePassCli.IsPublisher(" droidmonkey apps, llc "));
        Assert.False(KeePassCli.IsPublisher("Microsoft Corporation"));
        Assert.False(KeePassCli.IsPublisher("DroidMonkey Apps"));
        Assert.False(KeePassCli.IsPublisher(string.Empty));
        Assert.False(KeePassCli.IsPublisher(null));

        // A file nobody signed.
        using var temp = new TempFolder("axpass-tests");
        var planted = Path.Combine(temp.Path, KeePassCli.ExeName);
        File.WriteAllText(planted, "not a program");
        Assert.Null(AxKit.Core.Signatures.SignerName(planted));
        Assert.False(KeePassCli.SignedByKeePassXC(planted));

        // A program another publisher signed validly: the one running these tests, where it is signed.
        if (Environment.ProcessPath is { } running && AxKit.Core.Signatures.IsTrusted(running))
        {
            Assert.NotNull(AxKit.Core.Signatures.SignerName(running));
            Assert.False(KeePassCli.SignedByKeePassXC(running));
        }

        // KeePassXC's own tool, where it is installed (not on the build servers).
        var installed = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "KeePassXC", KeePassCli.ExeName);
        if (File.Exists(installed))
        {
            Assert.True(KeePassCli.SignedByKeePassXC(installed));
        }
    }

    /// <summary>The tool itself on a throwaway database, when KeePassXC is installed (not on the build servers, where it passes without running).</summary>
    [Fact]
    public void TheToolTakesThePasswordOnAPipe()
    {
        if (KeePassCli.Find(null) is not { } cli)
        {
            return;
        }

        using var temp = new TempFolder("axpass-tests");
        var folder = temp.Path;
        var db = Path.Combine(folder, "test.kdbx");
        const string pw = "test-master-1";
        Assert.True(KeePassCli.Run(cli, KeePassCli.On("db-create", db, ["-p"]), [pw, pw]).Succeeded);
        Assert.True(KeePassCli.Run(cli, KeePassCli.On("mkdir", db, null, "Email"), [pw]).Succeeded);
        Assert.True(KeePassCli.Run(cli, KeePassCli.On("add", db, ["-u", "sam", "-p"], "Email/Gmail"), [pw, "entry-1", "entry-1"]).Succeeded);
        var tree = PassTree.Parse(KeePassCli.Run(cli, KeePassCli.On("ls", db, ["-R", "-f"]), [pw]).Output);
        Assert.True(tree.HasEntry("Email/Gmail"));
        var entry = EntryFields.Parse(KeePassCli.Run(cli, KeePassCli.On("show", db, null, "Email/Gmail"), [pw]).Output);
        Assert.Equal("sam", EntryFields.ValueOf(entry, EntryFields.UserName));
        Assert.False(KeePassCli.Run(cli, KeePassCli.On("ls", db), ["wrong"]).Succeeded);
    }

    /// <summary>
    /// What axPass reads of the Recycle Bin, against the tool itself (PW-6.4; when KeePassXC is installed): the tool
    /// says the database has one; an entry removed arrives in a group, found by the listings; a second of its name
    /// makes two lines of one path, of which the tool reaches the first, the older one, which is why Ctrl+Z moves
    /// back only the one entry of a name; and an entry removed in the bin is in no group after.
    /// </summary>
    [Fact]
    public void TheToolsOwnOutputSaysWhatBecameOfADeletedEntry()
    {
        if (KeePassCli.Find(null) is not { } cli)
        {
            return;
        }

        using var temp = new TempFolder("axpass-bin");
        var db = Path.Combine(temp.Path, "test.kdbx");
        const string pw = "test-master-1";
        CliResult Run(string command, IEnumerable<string>? options, params string[] rest) => KeePassCli.Run(cli, KeePassCli.On(command, db, options, rest), [pw]);
        PassTree List() => PassTree.Parse(Run(KeePassCliTexts.List, KeePassCliTexts.ListOptions).Output);

        Assert.True(KeePassCli.Run(cli, KeePassCli.On(KeePassCliTexts.CreateDatabase, db, [KeePassCliTexts.PasswordPromptOption]), [pw, pw]).Succeeded);
        Assert.True(PassBin.IsOn(Run(KeePassCliTexts.Info, null).Output));
        Assert.True(Run(KeePassCliTexts.MakeGroup, null, "Email").Succeeded);
        Assert.True(Run(KeePassCliTexts.Add, [KeePassCliTexts.UserNameOption, "first"], "Gmail").Succeeded);
        Assert.True(Run(KeePassCliTexts.Add, [KeePassCliTexts.UserNameOption, "second"], "Email/Gmail").Succeeded);

        // A new database has no group for the bin yet: on, and not known which group.
        var start = List();
        Assert.Null(PassBin.Known(start, seen: null));
        var first = start.Nodes.Single(node => node.Path == "Gmail");
        Assert.Equal(DeleteFate.Recycled, PassBin.Fate(true, null, first));
        Assert.Equal(DeleteFate.NotKnown, PassBin.Fate(true, null, start.Nodes.Single(node => node.Path == "Email/Gmail")));

        Assert.True(Run(KeePassCliTexts.Remove, null, "Gmail").Succeeded);
        var one = List();
        var moved = Assert.Single(PassBin.Outcome(start, one, [first]));
        Assert.Equal(new Removed(first, KeePassCliTexts.RecycleBin, Sole: true), moved);
        Assert.Null(PassBin.Known(one, seen: null));
        Assert.Equal(KeePassCliTexts.RecycleBin, PassBin.Known(one, seen: moved.To));

        // A second entry of the same name: two in the bin, one path.
        var second = one.Nodes.Single(node => node.Path == "Email/Gmail");
        Assert.True(Run(KeePassCliTexts.Remove, null, "Email/Gmail").Succeeded);
        var two = List();
        Assert.Equal(new Removed(second, KeePassCliTexts.RecycleBin, Sole: false), Assert.Single(PassBin.Outcome(one, two, [second])));
        // The path reaches the older one, which is why the newer one is never moved back by it.
        var reached = EntryFields.Parse(Run(KeePassCliTexts.Show, null, PassTree.Join(KeePassCliTexts.RecycleBin, "Gmail")).Output);
        Assert.Equal("first", EntryFields.ValueOf(reached, EntryFields.UserName));

        // Removed in the bin: in no group afterwards, deleted for good.
        var inBin = two.Nodes.Single(node => node.Path == PassTree.Join(KeePassCliTexts.RecycleBin, "Gmail"));
        Assert.Equal(DeleteFate.ForGood, PassBin.Fate(true, KeePassCliTexts.RecycleBin, inBin));
        Assert.True(Run(KeePassCliTexts.Remove, null, inBin.Path).Succeeded);
        var three = List();
        Assert.Equal(new Removed(inBin, null, Sole: false), Assert.Single(PassBin.Outcome(two, three, [inBin])));
        Assert.Equal(1, three.Count(inBin.Path, isGroup: false));
    }

    /// <summary>
    /// What the tool does with the root's slash in front of a path, against the tool itself (when KeePassXC is
    /// installed; kdbx-notes 8, tried with 2.8.0): without it a bare title is looked for in every group; with it
    /// (as <see cref="KeePassCli.On"/> gives every path) each command axPass sends reaches the top alone, an entry
    /// can be added at the top while a group holds its title, and a group is found from the top only. Then two and
    /// three entries of one name in a group, which the tool makes by a move and by a new title, and of which a path
    /// reaches the first (PW-6.8). A later tool that changes any of it fails here.
    /// </summary>
    [Fact]
    public void The_tool_reads_a_path_with_the_slash_from_the_top_alone()
    {
        if (KeePassCli.Find(null) is not { } cli)
        {
            return;
        }

        using var temp = new TempFolder("axpass-slash");
        var db = Path.Combine(temp.Path, "test.kdbx");
        const string pw = "test-master-1";
        CliResult Run(string command, IEnumerable<string>? options, params string[] rest) => KeePassCli.Run(cli, KeePassCli.On(command, db, options, rest), [pw]);
        string? UserOf(string path) => Run(KeePassCliTexts.Show, KeePassCliTexts.ShowValueOptions(EntryFields.UserName), path) is { Succeeded: true } shown ? shown.Output.Trim() : null;
        PassTree List() => PassTree.Parse(Run(KeePassCliTexts.List, KeePassCliTexts.ListOptions).Output);

        Assert.True(KeePassCli.Run(cli, KeePassCli.On(KeePassCliTexts.CreateDatabase, db, [KeePassCliTexts.PasswordPromptOption]), [pw, pw]).Succeeded);
        Assert.True(Run(KeePassCliTexts.MakeGroup, null, "Email").Succeeded);
        Assert.True(Run(KeePassCliTexts.MakeGroup, null, "Email/Sub").Succeeded);
        Assert.True(Run(KeePassCliTexts.MakeGroup, null, "Other").Succeeded);
        Assert.True(Run(KeePassCliTexts.Add, [KeePassCliTexts.UserNameOption, "ingroup"], "Email/Bank one").Succeeded);

        // Without the slash, the fault: a bare title reaches the group's entry, and adding one at the top is refused.
        var bare = KeePassCli.Run(cli, [KeePassCliTexts.Show, KeePassCliTexts.Quiet, .. KeePassCliTexts.ShowValueOptions(EntryFields.UserName), db, "Bank one"], [pw]);
        Assert.Equal("ingroup", bare.Output.Trim());
        Assert.False(KeePassCli.Run(cli, [KeePassCliTexts.Add, KeePassCliTexts.Quiet, db, "Bank one"], [pw]).Succeeded);

        // With it, nothing at the top is reached when the top has none of the title, by any command axPass sends.
        Assert.Null(UserOf("Bank one"));
        Assert.False(Run(KeePassCliTexts.Show, KeePassCliTexts.ShowValueOptions(EntryFields.Password), "Bank one").Succeeded);
        Assert.False(Run(KeePassCliTexts.Edit, [KeePassCliTexts.UserNameOption, "x"], "Bank one").Succeeded);
        Assert.False(Run(KeePassCliTexts.Remove, null, "Bank one").Succeeded);
        Assert.False(Run(KeePassCliTexts.Move, null, "Bank one", "Other").Succeeded);
        Assert.Equal("ingroup", UserOf("Email/Bank one"));

        // An entry of the title at the top is added beside the group's, and each path reaches its own.
        Assert.True(Run(KeePassCliTexts.Add, [KeePassCliTexts.UserNameOption, "top"], "Bank one").Succeeded);
        Assert.Equal("top", UserOf("Bank one"));
        Assert.True(Run(KeePassCliTexts.Edit, [KeePassCliTexts.UserNameOption, "top-edited"], "Bank one").Succeeded);
        Assert.Equal("top-edited", UserOf("Bank one"));
        Assert.Equal("ingroup", UserOf("Email/Bank one"));

        // A group is found from the top only: Sub, which is inside Email, is no destination and no group to remove by its name alone.
        Assert.False(Run(KeePassCliTexts.Move, null, "Bank one", "Sub").Succeeded);
        Assert.False(Run(KeePassCliTexts.RemoveGroup, null, "Sub").Succeeded);
        Assert.True(List().HasGroup("Email/Sub"));

        // mv as source and destination, and back to the top by the root.
        Assert.True(Run(KeePassCliTexts.Move, null, "Bank one", "Other").Succeeded);
        Assert.True(List().HasEntry("Other/Bank one"));
        Assert.True(Run(KeePassCliTexts.Move, null, "Other/Bank one", KeePassCliTexts.Root).Succeeded);
        Assert.Equal("top-edited", UserOf("Bank one"));

        // rm takes the top one, and the bin's path brings it back.
        Assert.True(Run(KeePassCliTexts.Remove, null, "Bank one").Succeeded);
        var removed = List();
        Assert.False(removed.HasEntry("Bank one"));
        Assert.True(removed.HasEntry("Email/Bank one"));
        Assert.True(removed.HasEntry(PassTree.Join(KeePassCliTexts.RecycleBin, "Bank one")));
        Assert.True(Run(KeePassCliTexts.Move, null, PassTree.Join(KeePassCliTexts.RecycleBin, "Bank one"), KeePassCliTexts.Root).Succeeded);
        Assert.Equal("top-edited", UserOf("Bank one"));

        // Two of one name in a group, by a move onto the title: two lines, one row, counted twice; the path reaches the first.
        Assert.True(Run(KeePassCliTexts.Move, null, "Bank one", "Email").Succeeded);
        var two = List();
        Assert.Equal(2, two.Count("Email/Bank one", isGroup: false));
        Assert.Single(two.Level("Email"), node => node.Name == "Bank one");
        Assert.Equal(3, two.CountIn("Email"));
        Assert.Equal("ingroup", UserOf("Email/Bank one"));

        // A third, by a new title onto the name, which the tool does not refuse.
        Assert.True(Run(KeePassCliTexts.Add, [KeePassCliTexts.UserNameOption, "third"], "Email/Spare").Succeeded);
        Assert.True(Run(KeePassCliTexts.Edit, [KeePassCliTexts.TitleOption, "Bank one"], "Email/Spare").Succeeded);
        var three = List();
        Assert.Equal(3, three.Count("Email/Bank one", isGroup: false));
        Assert.Equal(4, three.CountIn("Email"));
        Assert.Equal("ingroup", UserOf("Email/Bank one"));
    }

    /// <summary>
    /// Two groups of one name in one group, against the tool itself (when KeePassXC is installed; kdbx-notes 8, tried
    /// with 2.8.0; PW-6.9). The tool refuses a second group of a name with <c>mkdir</c> and has no command that renames
    /// or moves a group, but makes them by two deletes of groups of one name (two in the Recycle Bin) and by a
    /// <c>merge</c> of two databases that each made a group of the name. <c>ls -R -f</c> lists each with what it holds,
    /// one after the other, under one path; the group's path reaches the first (<c>ls</c>, <c>rmdir</c>, and
    /// <c>add</c>, <c>mkdir</c> and <c>mv</c> into it), while a path under it reaches whichever group holds the first
    /// entry or group of that path, the second's too: the tool cannot tell the two apart, which is why axPass shows and
    /// sends nothing at or under such a path. A later tool that changes any of it fails here. Entries are told apart by
    /// their titles alone, never by a field's value.
    /// </summary>
    [Fact]
    public void The_tool_makes_groups_of_one_name_and_cannot_tell_them_apart()
    {
        if (KeePassCli.Find(null) is not { } cli)
        {
            return;
        }

        using var temp = new TempFolder("axpass-twin-groups");
        const string pw = "test-master-1";
        string Db(string name) => Path.Combine(temp.Path, name + ".kdbx");
        CliResult Run(string db, string command, IEnumerable<string>? options, params string[] rest) => KeePassCli.Run(cli, KeePassCli.On(command, Db(db), options, rest), [pw]);
        PassTree List(string db) => PassTree.Parse(Run(db, KeePassCliTexts.List, KeePassCliTexts.ListOptions).Output);
        List<string> Names(string db, string group) => [.. Run(db, KeePassCliTexts.List, null, group).Output.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(line => line.Trim())];
        void Create(string db) => Assert.True(KeePassCli.Run(cli, KeePassCli.On(KeePassCliTexts.CreateDatabase, Db(db), [KeePassCliTexts.PasswordPromptOption]), [pw, pw]).Succeeded);

        // mkdir refuses a second group of a name; mv and edit take entries only, so no group is renamed or moved onto one.
        Create("a");
        Assert.True(Run("a", KeePassCliTexts.MakeGroup, null, "Bank").Succeeded);
        Assert.False(Run("a", KeePassCliTexts.MakeGroup, null, "Bank").Succeeded);
        Assert.False(KeePassCli.Run(cli, [KeePassCliTexts.MakeGroup, KeePassCliTexts.Quiet, Db("a"), "Bank"], [pw]).Succeeded);
        Assert.True(Run("a", KeePassCliTexts.MakeGroup, null, "Spare").Succeeded);
        Assert.False(Run("a", KeePassCliTexts.Move, null, "Spare", "Bank").Succeeded);
        Assert.False(Run("a", KeePassCliTexts.Move, null, "Spare", KeePassCliTexts.Root).Succeeded);
        Assert.False(Run("a", KeePassCliTexts.Edit, [KeePassCliTexts.TitleOption, "Bank"], "Spare").Succeeded);
        Assert.Equal(1, List("a").Count("Bank", isGroup: true));

        // Two deletes of groups of one name: two groups of the name in the Recycle Bin, each listed with what it holds.
        Assert.True(Run("a", KeePassCliTexts.MakeGroup, null, "Old").Succeeded);
        Assert.True(Run("a", KeePassCliTexts.Add, null, "Old/First").Succeeded);
        Assert.True(Run("a", KeePassCliTexts.RemoveGroup, null, "Old").Succeeded);
        Assert.True(Run("a", KeePassCliTexts.MakeGroup, null, "Old").Succeeded);
        Assert.True(Run("a", KeePassCliTexts.Add, null, "Old/Second").Succeeded);
        Assert.True(Run("a", KeePassCliTexts.RemoveGroup, null, "Old").Succeeded);
        var bin = PassTree.Join(KeePassCliTexts.RecycleBin, "Old");
        var inBin = List("a");
        Assert.Equal(2, inBin.Count(bin, isGroup: true));
        Assert.Equal(bin, inBin.TwinGroupOf(PassTree.Join(bin, "Second"), isGroup: false));
        Assert.Equal(2, inBin.CountIn(KeePassCliTexts.RecycleBin));
        // The group's path lists the first; the second's entry is reached by its own path all the same.
        Assert.Equal(["First"], Names("a", bin));
        Assert.True(Run("a", KeePassCliTexts.Show, null, PassTree.Join(bin, "Second")).Succeeded);
        // rmdir by the path deletes the first for good, whatever was asked about.
        Assert.True(Run("a", KeePassCliTexts.RemoveGroup, null, bin).Succeeded);
        var left = List("a");
        Assert.Equal(1, left.Count(bin, isGroup: true));
        Assert.True(left.HasEntry(PassTree.Join(bin, "Second")));
        Assert.False(left.HasEntry(PassTree.Join(bin, "First")));

        // A merge of two copies of one database, each given a group Bank at the top and in Outer: two of each.
        Create("base");
        Assert.True(Run("base", KeePassCliTexts.MakeGroup, null, "Outer").Succeeded);
        File.Copy(Db("base"), Db("m"));
        File.Copy(Db("base"), Db("n"));
        foreach (var (db, mark) in new[] { ("m", "M"), ("n", "N") })
        {
            foreach (var group in new[] { "Bank", "Outer/Bank" })
            {
                Assert.True(Run(db, KeePassCliTexts.MakeGroup, null, group).Succeeded);
                Assert.True(Run(db, KeePassCliTexts.Add, null, PassTree.Join(group, "Same")).Succeeded);
                Assert.True(Run(db, KeePassCliTexts.Add, null, PassTree.Join(group, "Only" + mark)).Succeeded);
            }

            Assert.True(Run(db, KeePassCliTexts.MakeGroup, null, "Outer/Bank/Sub" + mark).Succeeded);
        }

        Assert.True(KeePassCli.Run(cli, ["merge", KeePassCliTexts.Quiet, "-s", Db("m"), Db("n")], [pw]).Succeeded);
        var merged = List("m");
        Assert.Equal(2, merged.Count("Bank", isGroup: true));
        Assert.Equal(2, merged.Count("Outer/Bank", isGroup: true));
        Assert.Equal(2, merged.Count("Bank/Same", isGroup: false));
        Assert.Equal(["Bank"], merged.Level("Outer").Select(node => node.Name));
        Assert.Equal("Outer/Bank", merged.TwinGroupOf("Outer/Bank/SubN", isGroup: true));
        Assert.Equal(2, merged.CountIn("Outer"));

        // The group's path reaches the first: ls lists it, and add, mkdir and mv put into it.
        Assert.Equal(["Same", "OnlyM"], Names("m", "Bank"));
        Assert.Equal(["Same", "OnlyM", "SubM/"], Names("m", "Outer/Bank"));
        Assert.True(Run("m", KeePassCliTexts.Add, null, "Bank/New").Succeeded);
        Assert.True(Run("m", KeePassCliTexts.MakeGroup, null, "Bank/NewSub").Succeeded);
        Assert.True(Run("m", KeePassCliTexts.MakeGroup, null, "Spare").Succeeded);
        Assert.True(Run("m", KeePassCliTexts.Add, null, "Spare/Mover").Succeeded);
        Assert.True(Run("m", KeePassCliTexts.Move, null, "Spare/Mover", "Bank").Succeeded);
        Assert.Equal(["Same", "OnlyM", "New", "Mover", "NewSub/"], Names("m", "Bank"));

        // A path under it reaches the second where only the second holds it: an entry, and a group to make a group in.
        Assert.True(Run("m", KeePassCliTexts.Show, null, "Bank/OnlyN").Succeeded);
        Assert.True(Run("m", KeePassCliTexts.Edit, [KeePassCliTexts.UserNameOption, "x"], "Bank/OnlyN").Succeeded);
        Assert.Equal(["[empty]"], Names("m", "Outer/Bank/SubN"));
        Assert.True(Run("m", KeePassCliTexts.MakeGroup, null, "Outer/Bank/SubN/Deep").Succeeded);
        Assert.True(List("m").HasGroup("Outer/Bank/SubN/Deep"));
        Assert.True(Run("m", KeePassCliTexts.Move, null, "Bank/OnlyN", "Spare").Succeeded);
        Assert.True(List("m").HasEntry("Spare/OnlyN"));

        // A title both hold reaches the first's: rm takes it, and the second's stays.
        Assert.True(Run("m", KeePassCliTexts.Remove, null, "Bank/Same").Succeeded);
        var removed = List("m");
        Assert.Equal(1, removed.Count("Bank/Same", isGroup: false));
        Assert.DoesNotContain("Same", Names("m", "Bank"));

        // rmdir by the path takes the first, with what it holds, into the Recycle Bin.
        Assert.True(Run("m", KeePassCliTexts.RemoveGroup, null, "Bank").Succeeded);
        var after = List("m");
        Assert.Equal(1, after.Count("Bank", isGroup: true));
        Assert.True(after.HasEntry("Bank/Same"));
        Assert.True(after.HasEntry(PassTree.Join(PassTree.Join(KeePassCliTexts.RecycleBin, "Bank"), "OnlyM")));

        // Again: the other, now the one of its name, joins it there as the second Bank of the Recycle Bin.
        Assert.True(Run("m", KeePassCliTexts.RemoveGroup, null, "Bank").Succeeded);
        var both = List("m");
        Assert.False(both.HasGroup("Bank"));
        Assert.Equal(2, both.Count(PassTree.Join(KeePassCliTexts.RecycleBin, "Bank"), isGroup: true));
    }
}
