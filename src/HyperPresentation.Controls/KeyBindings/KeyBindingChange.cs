// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>What changed in a <see cref="KeyBindingRegistry"/>.</summary>
/// <param name="Kind">What kind of change it was.</param>
/// <param name="ActionId">The action that changed, or empty when the change touched many.</param>
/// <param name="Snapshot">The bindings after the change.</param>
[DebuggerDisplay("KeyBindingChange: {Kind} {ActionId}")]
public sealed record KeyBindingChange(KeyBindingChangeKind Kind, string ActionId, KeyBindingSnapshot Snapshot);
