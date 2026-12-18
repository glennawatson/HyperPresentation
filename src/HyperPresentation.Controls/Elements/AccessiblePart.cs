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
    /// <summary>Gets the states the part has beyond the ones every part has, such as checked or expanded.</summary>
    public AccessibleStates States { get; init; }

    /// <summary>Gets a value indicating whether choosing the part checks and unchecks it.</summary>
    public bool IsCheckable { get; init; }
}
