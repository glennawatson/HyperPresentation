// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Input;

/// <summary>The bits a window system sets in an event's state for each modifier key.</summary>
/// <param name="Shift">The bit for Shift.</param>
/// <param name="Control">The bit for the key reported as Control.</param>
/// <param name="Alt">The bit for the key reported as Alt.</param>
/// <param name="Meta">The bit for the key reported as Meta.</param>
[DebuggerDisplay("ModifierMasks: shift {Shift}, control {Control}, alt {Alt}, meta {Meta}")]
public readonly record struct ModifierMasks(ulong Shift, ulong Control, ulong Alt, ulong Meta)
{
    /// <summary>Reads the modifier keys held from an event's state bits.</summary>
    /// <param name="state">The state bits.</param>
    /// <returns>The modifiers whose bits are set.</returns>
    public KeyModifiers Read(ulong state) =>
        ((state & Shift) != 0 ? KeyModifiers.Shift : KeyModifiers.None)
        | ((state & Control) != 0 ? KeyModifiers.Control : KeyModifiers.None)
        | ((state & Alt) != 0 ? KeyModifiers.Alt : KeyModifiers.None)
        | ((state & Meta) != 0 ? KeyModifiers.Meta : KeyModifiers.None);
}
