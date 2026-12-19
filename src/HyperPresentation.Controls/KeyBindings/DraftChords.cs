// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Tidies the keys someone gives a command.</summary>
internal static class DraftChords
{
    /// <summary>Gets the chords without any that repeat or are empty.</summary>
    /// <param name="chords">The chords.</param>
    /// <returns>The chords, in their order.</returns>
    internal static ImmutableArray<KeyChord> Distinct(ImmutableArray<KeyChord> chords)
    {
        if (chords.IsDefaultOrEmpty)
        {
            return [];
        }

        var kept = ImmutableArray.CreateBuilder<KeyChord>(chords.Length);
        foreach (var chord in chords)
        {
            if (!chord.IsEmpty && !kept.Contains(chord))
            {
                kept.Add(chord);
            }
        }

        return kept.ToImmutable();
    }

    /// <summary>Gives the chords a person chose, or <see langword="null"/> when they are the standard chords, so only differences are kept.</summary>
    /// <param name="user">The chords a person chose, or <see langword="null"/>.</param>
    /// <param name="standard">The standard chords.</param>
    /// <returns>The chords to keep.</returns>
    internal static ImmutableArray<KeyChord>? Normalise(ImmutableArray<KeyChord>? user, ImmutableArray<KeyChord> standard) =>
        user is { } chosen && !chosen.AsSpan().SequenceEqual(standard.AsSpan()) ? chosen : null;

    /// <summary>Makes an action from a default file's entry.</summary>
    /// <param name="entry">The entry.</param>
    /// <returns>The action.</returns>
    internal static KeyAction Made(KeyBindingEntry entry) =>
        new(entry.Action, entry.Label ?? entry.Action, entry.Category ?? string.Empty, entry.Description ?? string.Empty, entry.Scope ?? KeyScopes.App, Distinct(entry.Chords ?? []));
}
