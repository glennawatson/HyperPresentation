// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The chords to give one action.</summary>
/// <param name="Id">The action's id.</param>
/// <param name="Chords">The chords.</param>
[DebuggerDisplay("KeyEdit: {Id}")]
public readonly record struct KeyEdit(string Id, ImmutableArray<KeyChord> Chords);
