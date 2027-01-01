namespace AxKit.Core.Contracts;

/// <summary>
/// Whether two rows of keys meet: the same chord, heard in the same place, in the same state, with neither named as
/// standing in place of the other. The table is held to it by a test, and the user's own file of keys is to be.
/// </summary>
public static class KeyCollisions
{
    /// <summary>Every pair of rows that collide, in words.</summary>
    public static IReadOnlyList<string> Of(IReadOnlyList<KeyRow> rows)
    {
        var found = new List<string>();
        for (var i = 0; i < rows.Count; i++)
        {
            for (var j = i + 1; j < rows.Count; j++)
            {
                if (Collide(rows[i], rows[j]))
                {
                    var chord = rows[i].Chords.First(rows[j].Chords.Contains);
                    found.Add($"{chord}: {rows[i].Id} ({rows[i].Scope.Words}) and {rows[j].Id} ({rows[j].Scope.Words})");
                }
            }
        }

        return found;
    }

    public static bool Collide(KeyRow one, KeyRow other)
    {
        if (one.InPlaceOf == other.Id || other.InPlaceOf == one.Id)
        {
            return false;
        }

        return one.Chords.Any(chord => chord != Chord.NotDecided && other.Chords.Contains(chord))
            && SamePlace(one.Scope, other.Scope)
            && SameState(one, other);
    }

    /// <summary>
    /// Two rows of one state meet, and a row of no state meets the states that last (a text that fills its window, a list
    /// of which several rows may be selected). The other states are moments, and their key wins while they last.
    /// </summary>
    private static bool SameState(KeyRow one, KeyRow other)
    {
        if (one.State == other.State)
        {
            return true;
        }

        if (one.State != KeyState.Any && other.State != KeyState.Any)
        {
            return false;
        }

        var (stateful, plain) = one.State == KeyState.Any ? (other, one) : (one, other);
        return stateful.State switch
        {
            KeyState.SeveralSelectable => true,

            // Over the text of another window the full editor's own key wins (pieces.md, "Text of several lines", 8).
            KeyState.EditorText => plain.Scope.Reach is not (KeyReach.WindowType or KeyReach.Window)
                || WindowTable.Rows.Any(window => window.Type == WindowType.Editor && plain.Scope.IsHeardIn(window)),
            _ => false,
        };
    }

    private static bool SamePlace(KeyScope one, KeyScope other)
    {
        // Windows gives a key of any program to axKit before a window sees it, and a key of every window is heard in all.
        if (one.Reach is KeyReach.AnyProgram or KeyReach.EveryWindow || other.Reach is KeyReach.AnyProgram or KeyReach.EveryWindow)
        {
            return true;
        }

        if (one.Reach == KeyReach.Piece && other.Reach == KeyReach.Piece)
        {
            return one.Pieces.Any(piece => other.Pieces.Any(another => piece == another || Holds(piece).Contains(another) || Holds(another).Contains(piece)));
        }

        if (one.Reach == KeyReach.Piece || other.Reach == KeyReach.Piece)
        {
            var (pieces, windows) = one.Reach == KeyReach.Piece ? (one.Pieces, other) : (other.Pieces, one);
            return WindowTable.Rows.Any(window => windows.IsHeardIn(window)
                && pieces.Any(piece => PiecesOf(window).Contains(piece) && (windows.Pieces.Count == 0 || windows.Pieces.Contains(piece))));
        }

        return WindowTable.Rows.Any(window => one.IsHeardIn(window) && other.IsHeardIn(window))
            && (one.Pieces.Count == 0 || other.Pieces.Count == 0 || one.Pieces.Any(other.Pieces.Contains));
    }

    /// <summary>
    /// The pieces the parts of a window are made of. A dialog, a small box, the queue, an open menu and the terminal's
    /// screen take the place of the parts, so the window's own keys do not meet theirs.
    /// </summary>
    private static IReadOnlyList<PieceId> PiecesOf(WindowRow window) => window.Type switch
    {
        WindowType.Conversation => [PieceId.ReadOnlyText, PieceId.SeveralLines],
        WindowType.Editor => window.ReadsOnly ? [PieceId.ReadOnlyText] : [PieceId.SeveralLines],
        WindowType.Navigator => [PieceId.List],
        WindowType.Hotkey => [PieceId.FieldWithList, PieceId.OneLineField],
        _ => [PieceId.OneLineField, PieceId.List, PieceId.Button],
    };

    /// <summary>The pieces a component can hold with the focus on them.</summary>
    private static IReadOnlyList<PieceId> Holds(PieceId component) => component switch
    {
        PieceId.Dialog => [PieceId.Button, PieceId.List, PieceId.ListWithSettings, PieceId.ReadOnlyText, PieceId.OneLineField, PieceId.SeveralLines],
        PieceId.SmallBox => [PieceId.OneLineField],
        PieceId.Queue => [PieceId.Dialog, .. Holds(PieceId.Dialog)],
        PieceId.FieldWithList => [PieceId.OneLineField],
        _ => [],
    };
}
