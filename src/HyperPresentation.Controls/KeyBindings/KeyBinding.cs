// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>An action with the chords it has now, the chords it has when nobody has changed it, and whether someone has.</summary>
/// <param name="Action">The action.</param>
/// <param name="Standard">The chords the action has when nobody has changed it: the host's default file, or the action's own defaults.</param>
/// <param name="User">The chords a person chose, or <see langword="null"/> when they have not changed this action. An empty array means they removed every key.</param>
[DebuggerDisplay("KeyBinding: {Action.Id} changed {IsChanged}")]
public sealed record KeyBinding(KeyAction Action, ImmutableArray<KeyChord> Standard, ImmutableArray<KeyChord>? User)
{
    /// <summary>Gets the chords the action has now.</summary>
    public ImmutableArray<KeyChord> Chords => User ?? Standard;

    /// <summary>Gets a value indicating whether a person changed the action from its standard chords.</summary>
    public bool IsChanged => User is not null;
}
