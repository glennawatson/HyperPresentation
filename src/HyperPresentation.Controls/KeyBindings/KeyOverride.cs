// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The chords a person chose for an action the registry does not know yet, kept so saving the file does not lose them.</summary>
/// <param name="Action">The action's id.</param>
/// <param name="Chords">The chords.</param>
[DebuggerDisplay("KeyOverride: {Action}")]
public sealed record KeyOverride(string Action, ImmutableArray<KeyChord> Chords);
