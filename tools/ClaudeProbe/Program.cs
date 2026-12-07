// ClaudeProbe: a measuring tool for axChatCloud (Claude Code's non-interactive stream; docs/axChatCloud/stream-mode.md),
// never shipped and never started by axKit. Its first form was a scratch probe; its commands call it "probe".
//
//   probe stream [--only <case>] [--shape <file>] [--keep <folder>] [--model <name>]
//   probe stream --record <fixtures folder> [--only <case>] [--model <name>]
//                                      Claude Code's non-interactive stream measured, or recorded as fixtures: a set of cases played against the
//                                      installed Claude Code, kinds and times only (StreamProbe.cs, docs/axChatCloud/stream-mode.md)
//   probe permission-tool              (what Claude Code starts for "probe stream") the stand-in permission tool
//   probe ask                          (what Claude Code starts in the stream probe's cases of the relay) axKit's own relay
//
// See README.md in this folder.

using System.Text;

namespace Probe;

internal static class Program
{
    private static int Main(string[] args)
    {
        // First, and touching nothing else: this mode is one process for each run of Claude Code that starts it.
        if (args.Length >= 1 && args[0] == "permission-tool")
        {
            // The stand-in permission tool of "probe stream": a server over standard input and output, started by Claude Code.
            return StreamProbe.PermissionTool();
        }

        // axKit's own relay of a Claude Code's questions, the verb AxKit.exe has too (AskRelay): Claude Code starts
        // this program with it in the stream probe's cases of the relay, so that the code a window will depend on is
        // what answers. Decided here, before anything of the probe's own, as AxKit.exe decides it.
        if (args.Length >= 1 && args[0] == AxChatCloud.Core.Streaming.AskRelay.Verb)
        {
            AxChatCloud.Core.Streaming.AskRelay.Run();
            return 0;
        }

        Console.OutputEncoding = new UTF8Encoding(false);

        // One measurement, one version of Claude Code: it checks for updates as it starts and while it runs, and
        // the cases after an update would be another program's. What this program starts inherits it.
        Environment.SetEnvironmentVariable(AxKit.Core.ClaudeCodeProgram.NoBackgroundUpdateVariable, "1");
        try
        {
            if (args.Length > 0 && args[0] == "stream")
            {
                return StreamProbe.Run(args.Skip(1).ToArray());
            }

            Console.Error.WriteLine("Usage: probe stream [--only <case>] [--shape <file>] [--keep <folder>] [--model <name>]");
            return 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(Redactor.Redact(ex.ToString()));
            return 1;
        }
    }
}
