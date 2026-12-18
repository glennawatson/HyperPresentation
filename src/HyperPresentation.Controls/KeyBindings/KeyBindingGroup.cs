// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>The bindings of one category, as a list shows them.</summary>
/// <param name="Category">The category's name; empty for bindings with no category.</param>
/// <param name="Bindings">The bindings, sorted by label.</param>
[DebuggerDisplay("KeyBindingGroup: '{Category}' {Bindings.Length}")]
public sealed record KeyBindingGroup(string Category, ImmutableArray<KeyBinding> Bindings);
