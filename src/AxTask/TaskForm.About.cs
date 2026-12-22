using AxTask.Core;

namespace AxTask;

/// <summary>
/// About, Licence while a list is open (docs/axKit/SPEC.md AX-11.5a): an accepted action of the open list is named by
/// its action and its list, in place of "an action of a list, " and eight letters. The names are worked out as About
/// opens, from the list as it is then (<see cref="ListActions.WordsByMark"/>); nothing is stored or logged.
/// </summary>
public sealed partial class TaskForm
{
    /// <inheritdoc/>
    protected override string? AgreementWords(string mark) =>
        CurrentListDetails is { } config && ListActions.WordsByMark(_folder, config).TryGetValue(mark, out var words) ? words : null;
}
