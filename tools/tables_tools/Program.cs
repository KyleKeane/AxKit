using System.Text;

namespace Tables;

/// <summary>
/// The writer of the core. Exit code 0 when it is done, 1 when it was refused, 2 when the call is wrong, 3 when the
/// program is broken. The hook alone differs: each fault of it is a 2, the one code whose line Claude Code shows.
/// </summary>
public static class Program
{
    private const string Usage = """
        .\tools\tables_tools\core.ps1 <word> [--folder <folder>]
          help         prints this
          make-key     makes the two keys, once, and prints the use, the public half and the id of each
          yes-hook     not through core.ps1: Claude Code starts the installed program itself after its question tool,
                       %LOCALAPPDATA%\AxKit-core\program\Tables.exe, and it records the maintainer's answer to a proposal
            --folder   another folder than %LOCALAPPDATA%\AxKit-core
        """;

    public static int Main(string[] arguments)
    {
        Console.OutputEncoding = new UTF8Encoding(false);
        if (arguments is not (["make-key" or "yes-hook"] or ["make-key" or "yes-hook", "--folder", { Length: > 0 }]))
        {
            Console.WriteLine(Usage);
            return arguments is ["help"] ? 0 : 2;
        }

        var folder = arguments.Length == 3
            ? arguments[2]
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AxKit-core");
        return arguments[0] == "make-key" ? MakeKeys(folder) : RecordYes(folder);
    }

    private static int MakeKeys(string folder)
    {
        try
        {
            foreach (var key in new Keys(folder).Make())
            {
                Console.WriteLine($"use: {key.Use}");
                Console.WriteLine($"public: {key.Public}");
                Console.WriteLine($"id: {key.Id}");
            }

            return 0;
        }
        catch (Fault refused)
        {
            Console.Error.WriteLine($"No key was made: {refused.Message}.");
            return 1;
        }
        catch (Exception broken)
        {
            Console.Error.WriteLine($"No key was made: {broken.GetType().Name}.");
            return 3;
        }
    }

    private static int RecordYes(string folder)
    {
        try
        {
            using var input = Console.OpenStandardInput();
            YesHook.Run(input, folder);
            return 0;
        }
        catch (Exception fault)
        {
            // The kind alone: the message of a fault that is not our own could quote the record.
            var lead = fault is Fault { OfAnother: true } ? "Another proposal is at fault" : "The yes was not recorded";
            Console.Error.WriteLine($"{lead}: {(fault is Fault own ? own.Message : fault.GetType().Name)}.");
            return 2;
        }
    }
}
