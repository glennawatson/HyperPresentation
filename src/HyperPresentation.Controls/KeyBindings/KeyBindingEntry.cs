// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>One action's entry in a <c>.key.json</c> file.</summary>
/// <param name="Action">The action's id.</param>
/// <param name="Chords">
/// The chords, or <see langword="null"/> when the entry names none and leaves the action's chords alone. An empty array means the
/// action has no key.
/// </param>
/// <param name="Label">The short name people read, or <see langword="null"/> to leave it.</param>
/// <param name="Category">The group the action is listed under, or <see langword="null"/> to leave it.</param>
/// <param name="Description">One sentence saying what the action does, or <see langword="null"/> to leave it.</param>
/// <param name="Scope">The scope of the action, used when the entry defines an action; <see langword="null"/> for the host's scope.</param>
[DebuggerDisplay("KeyBindingEntry: {Action}")]
public sealed record KeyBindingEntry(string Action, ImmutableArray<KeyChord>? Chords, string? Label, string? Category, string? Description, string? Scope)
{
    /// <summary>Makes an entry that only sets chords, as a person's override file holds.</summary>
    /// <param name="action">The action's id.</param>
    /// <param name="chords">The chords.</param>
    /// <returns>The entry.</returns>
    public static KeyBindingEntry ForChords(string action, ImmutableArray<KeyChord> chords) => new(action, chords, null, null, null, null);
}
