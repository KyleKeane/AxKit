namespace AxProcess.Core;

/// <summary>What can be done to a service (SPEC.md PR-4.3).</summary>
public enum ServiceAction
{
    Start,
    Stop,
    Restart,
}

/// <summary>
/// The words of Start, Stop and Restart on a service (SPEC.md PR-4.3), pure: the status bar's words while it runs
/// and the one sentence said after it, from the <see cref="ServiceResult"/> of <see cref="ServiceManager"/>. The
/// Service Control Manager is <see cref="ServiceManager"/>'s; the window runs it on a background task.
/// </summary>
public static class ServiceChange
{
    /// <summary>The verb in a sentence of failure: "start", "stop", "restart".</summary>
    public static string Verb(ServiceAction action) => action switch
    {
        ServiceAction.Start => "start",
        ServiceAction.Stop => "stop",
        _ => "restart",
    };

    /// <summary>The words of the piece of work while it runs: "Starting Windows Update…".</summary>
    public static string Working(ServiceAction action, string displayName) => action switch
    {
        ServiceAction.Start => "Starting ",
        ServiceAction.Stop => "Stopping ",
        _ => "Restarting ",
    } + displayName + "…";

    /// <summary>The one sentence said after a start, a stop or a restart (PR-4.3).</summary>
    public static string Said(ServiceAction action, string displayName, ServiceResult result) => result switch
    {
        { Done: true } => action switch
        {
            ServiceAction.Start => "Started ",
            ServiceAction.Stop => "Stopped ",
            _ => "Restarted ",
        } + displayName,
        { TimedOut: true } => $"{displayName} is still {(action == ServiceAction.Stop ? "stopping" : "starting")}",
        { Denied: true } => $"Could not {Verb(action)} {displayName}: access is denied. Services need administrator rights to start and stop",
        _ => $"Could not {Verb(action)} {displayName}: {result.Error}",
    };
}
