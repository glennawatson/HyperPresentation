// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The state every panel keeps: the direction it lays children out in, the children, and its spacing.</summary>
/// <param name="orientation">The direction the children are laid out in.</param>
[DebuggerDisplay("PanelState: {Orientation}, {Children.Count} children")]
public sealed class PanelState(Orientation orientation)
{
    /// <summary>Gets the direction the children are laid out in.</summary>
    public Orientation Orientation { get; } = orientation;

    /// <summary>Gets the children, in order.</summary>
    public List<IElement> Children { get; } = [];

    /// <summary>Gets or sets the space between children, or NaN for the look's spacing.</summary>
    public double Spacing { get; set; } = double.NaN;

    /// <summary>Gets or sets the space inside the panel's edge, or NaN for the panel's own default.</summary>
    public double Padding { get; set; } = double.NaN;
}
