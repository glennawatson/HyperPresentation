// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Core.Accessibility;

/// <summary>The keys that use an element, written as the screen shows them.</summary>
/// <param name="Mnemonic">The key that chooses the element while it is on the screen, such as "N", or empty.</param>
/// <param name="Sequence">Every key pressed in turn to reach the element from the window, such as "Alt+F:N", or empty.</param>
/// <param name="Shortcut">The keys that do the same thing from anywhere, such as "Ctrl+N", or empty.</param>
[DebuggerDisplay("AccessibleKeys: {Mnemonic};{Sequence};{Shortcut}")]
public sealed record AccessibleKeys(string Mnemonic, string Sequence, string Shortcut)
{
    /// <summary>Gets the keys of an element that has none.</summary>
    public static AccessibleKeys None { get; } = new(string.Empty, string.Empty, string.Empty);

    /// <summary>Gets a value indicating whether no key uses the element.</summary>
    public bool IsEmpty => Mnemonic.Length == 0 && Sequence.Length == 0 && Shortcut.Length == 0;
}
