// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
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
    /// <summary>Gets the row's text; a default value, or one made with none, has none.</summary>
    public string Text
    {
        // A default value never runs the initializer, so the field can hold null whatever its type says.
        get => field ?? string.Empty;
        init;
    } = Text;

    /// <summary>Gets the shortcut shown at the row's end; a default value, or one made with none, has none.</summary>
    public string Shortcut
    {
        get => field ?? string.Empty;
        init;
    } = Shortcut;

    /// <summary>Gets the glyph shown before the text when the row is not ticked, or <see cref="GlyphKind.None"/>.</summary>
    public GlyphKind Glyph { get; init; } = GlyphKind.None;

    /// <summary>Gets the app-owned icon shown before the text when the row is not ticked, in place of <see cref="Glyph"/>.</summary>
    public IToolIcon? Icon { get; init; }

    /// <summary>Gets the name of an icon in the window's icon sets shown before the text when the row is not ticked, or empty; <see cref="Glyph"/> shows when no set has it.</summary>
    public string IconName
    {
        get => field ?? string.Empty;
        init;
    } = string.Empty;

    /// <summary>Gets the colour shown before the text in place of an icon, as 0xAARRGGBB, or 0 for none.</summary>
    public uint Swatch { get; init; }

    /// <summary>Gets the columns the row's menu keeps before its labels; one for icons unless asked.</summary>
    public MenuColumns Columns { get; init; } = MenuColumns.Icons;

    /// <summary>Gets a value indicating whether the row is one of a set of choices, ticked with a dot rather than a check.</summary>
    public bool IsRadio { get; init; }

    /// <summary>Gets a value indicating whether the row is a heading over the rows after it, which is never chosen.</summary>
    public bool IsHeading { get; init; }

    /// <summary>Gets where the access key's character is in <see cref="Text"/>, underlined, or <see langword="null"/> for none.</summary>
    public int? AccessKeyAt { get; init; }
}
