using System.Text;
using AxAutomate.Core;

namespace AxAutomate;

/// <summary>
/// The page of the API as a contract written, or checked (docs/axKit/app-kit.md AK-2.7): <c>AxAutomate --api [--check]
/// [--repository &lt;folder&gt;]</c>, which <c>tools/api-page.ps1</c> runs. It plays nothing and takes no lock. It reads
/// the command inventory and <c>docs/axKit/api.json</c>, names every problem of the two together
/// (<see cref="ApiContract.Problems"/>) and, when there is none, writes <see cref="ApiContract.Page"/> to
/// <c>docs/axKit/api.md</c> with CRLF, UTF-8 without a byte order mark. With <c>--check</c> it writes nothing and
/// compares, line ends aside. The exit code is 0 when the page was written or is current, 1 when a file is missing or
/// does not read, when there is a problem, or under <c>--check</c> when the page is missing or not what it would be.
/// </summary>
internal static class ApiRun
{
    public static int Run(string repository, bool check, Action<string> say)
    {
        var inventoryPath = Full(repository, InventoryRun.File);
        var apiPath = Full(repository, ApiContract.File);
        if (!File.Exists(inventoryPath) || !File.Exists(apiPath))
        {
            say($"{InventoryRun.File} or {ApiContract.File} is missing: the page joins the two.");
            return 1;
        }

        var inventory = CommandInventory.Read(File.ReadAllText(inventoryPath));
        if (inventory.Count == 0)
        {
            say($"{InventoryRun.File} is not a command inventory of the format \"{CommandInventory.Format}\", or holds no app.");
            return 1;
        }

        ApiFile api;
        try
        {
            api = ApiContract.Read(File.ReadAllText(apiPath));
        }
        catch (FormatException refused)
        {
            say(refused.Message);
            return 1;
        }

        var problems = ApiContract.Problems(inventory, api);
        foreach (var problem in problems)
        {
            say(problem);
        }

        if (problems.Count > 0)
        {
            say($"{ApiContract.PagePath} is not written while {ApiContract.File} and the inventory disagree: correct the file as the lines say, or write the inventory anew.");
            return 1;
        }

        var page = ApiContract.Page(ApiContract.Lines(inventory, api), api);
        var pagePath = Full(repository, ApiContract.PagePath);
        if (check)
        {
            var now = File.Exists(pagePath) ? File.ReadAllText(pagePath).ReplaceLineEndings("\n") : null;
            if (now == page)
            {
                say($"{ApiContract.PagePath} is current.");
                return 0;
            }

            say($"{ApiContract.PagePath} is not what {ApiContract.File} and the inventory give: run tools\\api-page.ps1 and commit what it writes.");
            return 1;
        }

        var text = page.Replace("\n", "\r\n", StringComparison.Ordinal);
        File.WriteAllText(pagePath, text, new UTF8Encoding(false));
        say($"Wrote {ApiContract.PagePath}: {Encoding.UTF8.GetByteCount(text):N0} bytes.");
        return 0;
    }

    private static string Full(string repository, string path) =>
        Path.Combine(repository, path.Replace('/', Path.DirectorySeparatorChar));
}
