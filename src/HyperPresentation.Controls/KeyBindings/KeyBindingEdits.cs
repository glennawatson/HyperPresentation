// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Edits that touch more than one binding of a draft.</summary>
public static class KeyBindingEdits
{
    /// <summary>Gives an action one chord and removes the chord from every other action of the same scope.</summary>
    /// <param name="draft">The draft.</param>
    /// <param name="edit">The action and the chord to give it; no chord removes every key from the action.</param>
    /// <returns><see langword="true"/> when the action exists and something changed.</returns>
    public static bool Take(KeyBindingDraft draft, in KeyEdit edit)
    {
        if (draft.IndexOf(edit.Id) < 0)
        {
            return false;
        }

        var changed = false;
        var chord = edit.Chords.IsDefaultOrEmpty ? default : edit.Chords[0];
        foreach (var other in draft.Build(0).Conflicts(edit.Id, chord))
        {
            changed |= draft.SetChords(other.Action.Id, Without(other.Chords, chord));
        }

        return draft.SetChords(edit.Id, edit.Chords) || changed;
    }

    /// <summary>Gets chords without one of them.</summary>
    /// <param name="chords">The chords.</param>
    /// <param name="removed">The chord to leave out.</param>
    /// <returns>The other chords, in their order.</returns>
    private static ImmutableArray<KeyChord> Without(ImmutableArray<KeyChord> chords, KeyChord removed)
    {
        var kept = ImmutableArray.CreateBuilder<KeyChord>(chords.Length);
        foreach (var chord in chords)
        {
            if (chord != removed)
            {
                kept.Add(chord);
            }
        }

        return kept.ToImmutable();
    }
}
