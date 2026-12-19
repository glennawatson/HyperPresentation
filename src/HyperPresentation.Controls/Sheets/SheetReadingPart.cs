// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Sheets;

/// <summary>One thing on a sheet as a screen reader reads it.</summary>
/// <param name="Role">What it is, such as a heading, a paragraph or a link.</param>
/// <param name="Name">What is spoken first: its words, or a field's label.</param>
/// <param name="Area">Where it is on the sheet, in sheet units.</param>
[DebuggerDisplay("SheetReadingPart: {Role} {Name}")]
public sealed record SheetReadingPart(AccessibleRole Role, string Name, LayoutRect Area)
{
    /// <summary>Gets a longer note, or empty.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Gets the characters someone can read through one by one, such as a field's value, or <see langword="null"/> for none.</summary>
    public string? Text { get; init; }

    /// <summary>Gets a heading's level from 1, or 0 for anything else.</summary>
    public int HeadingLevel { get; init; }

    /// <summary>Gets its place among the items of its list from 1, or 0 when it is in none.</summary>
    public int Position { get; init; }

    /// <summary>Gets how many items its list has, or 0.</summary>
    public int SetSize { get; init; }

    /// <summary>Gets the states it has beyond being there, such as checked or read only.</summary>
    public AccessibleStates States { get; init; }

    /// <summary>Gets a value indicating whether it can be pressed and take the keyboard, as a link or a field can.</summary>
    public bool IsUsable { get; init; }
}
