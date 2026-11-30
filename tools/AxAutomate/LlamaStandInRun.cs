// The stand-in of llama-server for axChat's window scripts (docs/axChat/SPEC.md CH-9.2, CH-10; tools/LlamaStandIn):
// the program is built beside this runner (a project reference), and its path is in AXKIT_LLAMA_STANDIN for every
// window and run step of a run, so that a script writes it into axChat's settings as the server program:
//
//   mkdir home\AxKit
//   run echo {"serverProgram": "%AXKIT_LLAMA_STANDIN:\=\\%", "modelsFolder": "%CD:\=\\%\\models"}> home\AxKit\axChat.json
//
// A script with the header line "# Llama stand-in" also gets, while it plays, HF_TOKEN and LLAMA_ARG_HOST of no worth
// in this runner's environment, which its windows inherit: axChat's launcher must leave them out of the server's
// environment, and the stand-in writes which such names it got. They are taken away again when the script ends.

namespace AxAutomate;

internal sealed class LlamaStandInRun : IDisposable
{
    /// <summary>The variable that holds the stand-in's path.</summary>
    public const string Variable = "AXKIT_LLAMA_STANDIN";

    /// <summary>The header line that asks for the variables a launcher must leave out.</summary>
    public const string Header = "# Llama stand-in";

    /// <summary>The variables of no worth a script of the stand-in plays with, which axChat's launcher must not hand on.</summary>
    private static readonly (string Name, string Value)[] Planted = [("HF_TOKEN", "stand-in-token-of-no-worth"), ("LLAMA_ARG_HOST", "0.0.0.0")];

    private LlamaStandInRun()
    {
    }

    /// <summary>The stand-in's program beside this runner.</summary>
    public static string ProgramPath() => Path.Combine(AppContext.BaseDirectory, "LlamaStandIn.exe");

    /// <summary>The variables planted for a script with the header line; null for any other script.</summary>
    public static LlamaStandInRun? ForScript(IReadOnlyList<string> lines, Action<string> say)
    {
        if (!lines.Any(line => line.TrimEnd() == Header))
        {
            return null;
        }

        foreach (var (name, value) in Planted)
        {
            Environment.SetEnvironmentVariable(name, value);
        }

        say("   llama stand-in: HF_TOKEN and LLAMA_ARG_HOST planted for the script");
        return new LlamaStandInRun();
    }

    public void Dispose()
    {
        foreach (var (name, _) in Planted)
        {
            Environment.SetEnvironmentVariable(name, null);
        }
    }
}
