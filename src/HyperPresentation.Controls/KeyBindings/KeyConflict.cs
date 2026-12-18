// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Two actions of one scope that have the same chord.</summary>
/// <param name="First">The action defined first, which the chord reaches.</param>
/// <param name="Second">The action defined later, which the chord does not reach.</param>
/// <param name="Chord">The shared chord.</param>
[DebuggerDisplay("KeyConflict: {First.Action.Id} and {Second.Action.Id}")]
public sealed record KeyConflict(KeyBinding First, KeyBinding Second, KeyChord Chord);
