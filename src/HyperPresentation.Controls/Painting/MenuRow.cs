// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Shapes;

namespace HyperPresentation.Controls.Painting;

/// <summary>What one row of a menu shows.</summary>
/// <param name="Text">The label.</param>
/// <param name="Shortcut">The keys that do the same, shown against the row's end; empty for none.</param>
/// <param name="Checkable">Whether the row is an option that is on or off, which leaves room for a tick.</param>
/// <param name="Submenu">Whether the row opens another menu, which shows an arrow at its end.</param>
[DebuggerDisplay("MenuRow: {Text}")]
public readonly record struct MenuRow(string Text, string Shortcut, bool Checkable, bool Submenu)
{
    /// <summary>Gets the glyph shown before the text when the row is not ticked, or <see cref="GlyphKind.None"/>.</summary>
    public GlyphKind Glyph { get; init; } = GlyphKind.None;

    /// <summary>Gets a value indicating whether the row is one of a set of choices, ticked with a dot rather than a check.</summary>
    public bool IsRadio { get; init; }

    /// <summary>Gets a value indicating whether the row is a heading over the rows after it, which is never chosen.</summary>
    public bool IsHeading { get; init; }
}
