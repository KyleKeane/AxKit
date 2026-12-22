using AxKit.Core;
using AxKit.Core.Events;
using AxKit.Forms;
using AxTask.Core;

namespace AxTask;

/// <summary>
/// Navigation, Query this list (SPEC.md TK-4.14; docs/axKit/item-query.md; the maintainer's answer of 2026-12-22, "The
/// window command now"): one line typed as <c>tools\item.ps1 query</c> takes it, read against the list's configuration
/// in the field (a line that does not read is refused there in the query's own words), run over the list shown with its
/// archive (<see cref="ItemQuery.Answer"/>), and the items that match shown in the search's level (<see cref="SearchLevel"/>
/// with its query), where nothing is made or moved, Right and Enter open an item where it lives and Escape goes back to
/// the list. The rules are <c>AxKit.Core/ItemQuery</c>'s; this file only asks and shows.
/// </summary>
public sealed partial class TaskForm
{
    /// <summary>The query typed last, which the field starts with.</summary>
    private string _lastQuery = string.Empty;

    /// <summary>The list a query runs over: the list shown, or, from a query's own level, the list it ran over; null at the top, in a smart list and in the search.</summary>
    private string? QueriedList() =>
        _search is { Query: not null } shown ? shown.Back.Folder
        : _search is null && _smart is null && !AtTop ? _folder
        : null;

    /// <summary>Navigation, Query this list: the field, refused where there is no list or its configuration does not read.</summary>
    private void QueryList()
    {
        if (QueriedList() is not { } folder)
        {
            Refuse(QueryNoList);
            return;
        }

        var (config, refused) = ItemQuery.ListOf(folder);
        if (config is null)
        {
            Refuse(refused!);
            return;
        }

        AskText("Query this list",
            "One line: the conditions, each a field, a comparison and a value, such as Priority is High, joined all with and or all with or; then, each after a semicolon, open or closed, by and the fields to order by, and count for the count alone. The list and its own folder under the Archive are read; nothing is changed. Escape goes back to the list.",
            "Type the query:", "Type the query", _lastQuery, "&Query",
            typed => RunQuery(folder, typed.Trim()),
            typed => ItemQuery.Parse(typed, config, Today).Refused, emptyMessage: ItemQuery.EmptyQuery, byUser: true);
    }

    /// <summary>What Query this list says where no list is shown.</summary>
    private const string QueryNoList = "Open a list first: a query runs over the list you are in";

    /// <summary>
    /// The query run over the list (IQ-2): refused in its own words when the list changed since the field opened; the
    /// count alone said for a query that says count, and for one that finds nothing ("No item matches."); otherwise the
    /// items that match, as the query orders them, in the search's level, its name the query and its count.
    /// </summary>
    private void RunQuery(string folder, string text)
    {
        _lastQuery = text;
        var answer = ItemQuery.Answer(text, folder, Today);
        if (answer.Result is not { } result)
        {
            Refuse(answer.Refused!);
            return;
        }

        if (result.Matched.Count == 0)
        {
            EventDoor.Raise(EventKind.NothingFound, EventSound.Edge);
            Announce(ItemQuery.CountLine(result), true);
            return;
        }

        if (result.Query.CountOnly)
        {
            Announce(ItemQuery.CountLine(result), true);
            return;
        }

        var back = _search?.Back ?? new SearchReturn(_project, _projectName, _folder, _smart, SelectedKey());
        var top = back.Project ?? _settings.TopFolder;
        var place = back.Project is null ? string.Empty : back.ProjectName ?? PathName.Of(back.Project);
        var hits = result.Matched
            .Select(item => new SearchHit(item.Path, top, place, ItemFolder.ListName(top, Path.GetDirectoryName(item.Path)!), ItemQuery.TitleOf(item)))
            .ToList();
        _search = new SearchLevel(text, hits, back, result.Query, result.NotRead);
        _project = null;
        _projectName = null;
        _smart = null;
        _folder = TopFolder;
        Fill(select: null);
        Navigator.Select();
        AnnounceLevel();
    }

    /// <summary>
    /// The query's level (IQ-11): each item it found, read again, its title first and then what the query's line says
    /// of it, "Fix the tap, open, Priority High"; the name the query and its count, "Query Priority is High, 2 items
    /// match: 1 open and 1 closed".
    /// </summary>
    private static string ReadQuery(SearchLevel search, Query query, List<ItemRow> rows)
    {
        var shown = new List<QueryItem>();
        foreach (var hit in search.Hits)
        {
            if (ItemFolder.ReadItem(hit.Path) is not { } item)
            {
                continue;
            }

            var name = ItemFolder.NameOf(item);
            // IQ-9.1: closed when read from an archive, or when its Done, in its file, is true.
            var found = new QueryItem(hit.Path, item.Flat, ItemQuery.IsArchive(Path.GetDirectoryName(hit.Path)!) || FieldTypes.IsTrue(item.Flat.Value("Done")));
            shown.Add(found);
            rows.Add(new ItemRow(false, hit.Path, name, $"{name}, {string.Join(", ", ItemQuery.Parts(query, found))}", new FoundItem(hit, item)));
        }

        return $"Query {search.Words}, {ItemQuery.CountLine(new QueryResult(query, shown, search.NotRead)).TrimEnd('.')}";
    }
}
