// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>One part of an element as a screen reader reads it, such as a day of a calendar.</summary>
/// <param name="Name">What a reader speaks first.</param>
/// <param name="Description">A longer note, or empty.</param>
/// <param name="IsSelected">Whether the part is chosen.</param>
/// <param name="IsDisabled">Whether the part cannot be used although its element can.</param>
/// <param name="Bounds">Where the part is, in window pixels.</param>
[DebuggerDisplay("AccessiblePart: {Name}")]
public readonly record struct AccessiblePart(string Name, string Description, bool IsSelected, bool IsDisabled, LayoutRect Bounds)
{
    /// <summary>Gets what the part is, or <see cref="AccessibleRole.Unknown"/> for the role every part of its element has.</summary>
    public AccessibleRole Role { get; init; }

    /// <summary>Gets a heading's level from 1, or 0 for anything else.</summary>
    public int HeadingLevel { get; init; }

    /// <summary>Gets the place of a part with a role of its own among the items of its list, from 1, or 0 when it is in none.</summary>
    public int Position { get; init; }

    /// <summary>Gets how many items that list has, or 0.</summary>
    public int SetSize { get; init; }

    /// <summary>Gets the characters a reader can go through one by one, or <see langword="null"/> for none.</summary>
    public AccessibleText? Text { get; init; }

    /// <summary>Gets a value indicating whether the part is only there to be read, so it cannot be pressed or take the keyboard.</summary>
    public bool IsStatic { get; init; }

    /// <summary>Gets the states the part has beyond the ones every part has, such as checked or expanded.</summary>
    public AccessibleStates States { get; init; }

    /// <summary>Gets a value indicating whether choosing the part checks and unchecks it.</summary>
    public bool IsCheckable { get; init; }
}
