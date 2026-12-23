using System.Text.Json.Nodes;
using AxKit.Core;
using AxKit.Core.Mcp;
using AxKit.Forms;
using AxTask.Core;

namespace AxTask;

/// <summary>
/// axTask's part of axKit Tools (docs/axKit/mcp.md MC-8, SPEC.md TK-8): <c>axkit_task_lists</c>, <c>axkit_task_items</c>
/// and <c>axkit_task_add</c>, answered on the window's thread after the window base's refusals
/// (<c>AxKitForm.McpApp</c>). Only this window's top folder and the projects it found are reached (MC-D12); an item is
/// added through <see cref="Commit"/> as New item adds one, so that Ctrl+Z takes it back and the window says who added it.
/// </summary>
public sealed partial class TaskForm
{
    protected override object? McpAppRequest(string tool, JsonObject arguments, string client) => tool switch
    {
        // TK-10.6: the window of Add a task is the user's form alone, with no tool of its own.
        _ when _quick is not null => null,
        McpTools.TaskLists => McpLists(),
        McpTools.TaskItems => McpItems(arguments),
        McpTools.TaskAdd => McpAdd(arguments, client),
        _ => null,
    };

    /// <summary>
    /// What this window holds for axKit Tools (MC-7.0a) beyond the level its title names: the top folder shown (a
    /// project entered is one, and so is a folder in axKit's own folders the window was started on, Help, Your reports),
    /// the user's own, whose lists the typed tools read, the project folders whose items it gathers, and while a search
    /// is shown the top it was started from, whose items it gathers too when that is a start folder of its own (TK-4.5b);
    /// a window that holds one in axKit's own folders serves no tool. <see cref="PlacesChanged"/> is called where the
    /// projects change; the folders and the search change with a level's fill, which sets the title.
    /// </summary>
    protected override IEnumerable<string> PlacesHeld => [.. base.PlacesHeld, TopFolder, _settings.TopFolder, .. _search?.Back.Project is { } from ? [from] : Array.Empty<string>(), .. (_projects ?? []).Select(project => project.Path)];

    // Security rule SR-36: axKit Tools' typed tools over axTask's lists add an item only while axTask's control is on.
    /// <summary>
    /// The lists the tools reach: the user's own top folder, never a project shown as the top, and the projects found
    /// so far; never a list in axKit's own folders (MC-7.0a), which the tools do not find. <paramref name="axKits"/> is
    /// the judgement asked of each list's folder: the full one off the window's thread (<see cref="ToolDoor.IsAxKitPlace"/>,
    /// in the reads' task), the one of the path as written on it (<see cref="ToolDoor.IsAxKitPlaceAsWritten"/>, an add,
    /// whose write <c>Changes</c> judges in full, ToolDoor.ItemEdit).
    /// </summary>
    private static List<ReachableList> OutsideAxKit(IEnumerable<ReachableList> lists, Func<string, bool> axKits) => [.. lists.Where(list => !axKits(list.Folder))];

    /// <summary>
    /// TK-8.1: every list with its counts; a note while the projects are still being looked for. Every item of every
    /// list is read, which across the projects can be many files, so the read runs off the window's thread with the
    /// folders taken here, as the search does (bundle rule 3); the pipe's thread waits for it.
    /// </summary>
    private Task<object> McpLists()
    {
        var top = _settings.TopFolder;
        var projects = _projects ?? [];
        var stillLooking = _projects is null && _settings.ProjectFolders.Count > 0;
        return Task.Run(object () =>
        {
            var lists = OutsideAxKit(TaskTools.Lists(top, projects), ToolDoor.IsAxKitPlace).Select(list =>
            {
                var items = ItemFolder.Read(list.Folder).Items;
                return new
                {
                    name = list.Name,
                    place = list.Place,
                    items = items.Count,
                    notDone = items.Count(item => TaskRules.IsTask(item.Document) && !TaskRules.IsDone(item.Document)),
                };
            }).ToArray();
            return new
            {
                lists,
                projects = stillLooking ? "The window is still looking for the lists of its project folders: ask again in a moment for theirs." : null,
            };
        });
    }

    /// <summary>
    /// TK-8.1: one list's items with their fields; done ones only when asked for. The lists found, judged and read off
    /// the window's thread with the folders taken here, as <see cref="McpLists"/> does (bundle rule 3).
    /// </summary>
    private Task<object> McpItems(JsonObject arguments)
    {
        var top = _settings.TopFolder;
        var projects = _projects ?? [];
        var named = McpProtocol.Text(arguments["list"]);
        var withDone = arguments["done"] is JsonValue flag && ((flag.TryGetValue<bool>(out var on) && on) || (flag.TryGetValue<string>(out var text) && text.Equals("true", StringComparison.OrdinalIgnoreCase)));
        return Task.Run(object () =>
        {
            var (list, refused) = TaskTools.Find(OutsideAxKit(TaskTools.Lists(top, projects), ToolDoor.IsAxKitPlace), named);
            if (list is null)
            {
                return new { error = refused };
            }

            var items = ItemFolder.Read(list.Folder).Items;
            var shown = items.Where(item => withDone || !TaskRules.IsDone(item.Document)).ToList();
            return new
            {
                list = list.Name,
                items = new JsonArray([.. shown.Select(item => (JsonNode)TaskTools.ItemOf(item))]),
                doneLeftOut = items.Count - shown.Count,
            };
        });
    }

    /// <summary>
    /// TK-8.3: a new item in the named list, made from its template with the values given (<see cref="TaskTools.NewItem"/>),
    /// at a free name (<see cref="ItemFiles.FreePath"/>), through <see cref="Commit"/>: one step Ctrl+Z takes back, the
    /// panes filled again (the new item selected when its list is the one shown), "Claude added Call the dentist to
    /// Personal" said, a chime when the window is behind. The switch, a notice, a dialog and the user's typing were
    /// refused by the window base; a rename open here is refused too, since filling the list would end it.
    /// </summary>
    private object McpAdd(JsonObject arguments, string client)
    {
        if (!NotRenaming())
        {
            return new { error = "The user is renaming in the axTask window: ask again once that is done." };
        }

        var (list, refused) = TaskTools.Find(OutsideAxKit(TaskTools.Lists(_settings.TopFolder, _projects ?? []), ToolDoor.IsAxKitPlaceAsWritten), McpProtocol.Text(arguments["list"]));
        if (list is null)
        {
            return new { error = refused };
        }

        var values = new List<KeyValuePair<string, string>>();
        if (arguments["fields"] is JsonObject fields)
        {
            foreach (var (name, node) in fields)
            {
                if (node is not JsonValue value)
                {
                    return new { error = $"{name}: a field's value is a text, such as \"2026-11-18\"." };
                }

                values.Add(new(name, value.TryGetValue<string>(out var text) ? text : value.ToJsonString()));
            }
        }
        else if (arguments["fields"] is not null)
        {
            return new { error = "fields is an object of field titles and texts, such as {\"Due\": \"2026-11-18\"}." };
        }

        // The list's configuration gives the item its fields. A list of the earlier format, and one whose
        // configuration does not read, take nothing until the user has converted or mended them (AF-13.6, AF-11.7).
        if (ItemFolder.IsEarlier(list.Folder))
        {
            return new { error = $"{list.Name} is written in axTask's earlier format: the user converts it in the axTask window first (Enter on the list)." };
        }

        var read = ItemFolder.ReadConfig(list.Folder);
        if (read is { Config: null, Text: not null })
        {
            return new { error = $"The configuration of {list.Name} does not read, so nothing is added to the list: the user mends it first ({BundleKeys.Text(AxTaskKeys.OpenInAxJson)} on the list)." };
        }

        var config = read.Config ?? ItemFolder.StarterConfig(list.Folder);
        var (item, wrong) = TaskTools.NewItem(McpProtocol.Text(arguments["title"]), config.ItemFields, values, DateOnly.FromDateTime(DateTime.Now));
        if (item is null)
        {
            return new { error = wrong };
        }

        var title = item.Title;
        var path = ItemFiles.FreePath(list.Folder, ItemFiles.FileStem(title), ".json");
        var said = $"{McpRun.Speaker(client)} added {title} to {list.Name}";
        var shownHere = _smart is null && !Gathered && _folder.Equals(list.Folder, StringComparison.OrdinalIgnoreCase);
        var file = TaskRules.WithCreated(ItemFolder.NewItemFile(item, config), config, DateTime.Now);
        if (!Commit(new Step(NewItemParts(list.Folder, (config, read.Text), path, file), said), shownHere ? path : SelectedKey()))
        {
            return new { error = $"{title} could not be written; the window shows why." };
        }

        ChimeForMcp();
        return new { added = title, list = list.Name, said, item = TaskTools.ItemOf(new ItemFile(path, file, config, file.ToText())) };
    }
}
