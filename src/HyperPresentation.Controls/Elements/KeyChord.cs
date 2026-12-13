// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.Elements;

/// <summary>A key and the modifiers held with it, such as Control+Shift+S; the default is no shortcut.</summary>
/// <param name="Key">The key; <see cref="Key.Other"/> for none.</param>
/// <param name="Modifiers">The modifiers held with it.</param>
[DebuggerDisplay("KeyChord: {Modifiers}+{Key}")]
public readonly record struct KeyChord(Key Key, KeyModifiers Modifiers)
{
    /// <summary>Gets a value indicating whether the chord has no key.</summary>
    public bool IsEmpty => Key == Key.Other;
}
