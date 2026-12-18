// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;

namespace HyperPresentation.Controls.Elements;

/// <summary>An element that lays out others one after another, as a KDE box layout does. <see cref="Panels"/> does the work.</summary>
public interface IPanel : IElement
{
    /// <summary>Gets the direction the children are laid out in.</summary>
    Orientation Orientation { get; }

    /// <summary>Gets the children, in order.</summary>
    IReadOnlyList<IElement> Children { get; }

    /// <summary>Gets or sets the space between children in device pixels, or NaN for the look's spacing.</summary>
    [Range(0.0, double.PositiveInfinity)]
    double Spacing { get; set; }

    /// <summary>Gets or sets the space inside the panel's edge in device pixels, or NaN for the panel's own default.</summary>
    [Range(0.0, double.PositiveInfinity)]
    double Padding { get; set; }

    /// <summary>Gets the panel's own state: its direction, children and spacing.</summary>
    PanelState PanelState { get; }

    /// <summary>Adds a child at the end.</summary>
    /// <param name="child">The child, which must not be in another panel or tree.</param>
    /// <exception cref="InvalidOperationException">The child is already in a panel or a tree.</exception>
    void Add(IElement child);

    /// <summary>Takes a child out.</summary>
    /// <param name="child">The child.</param>
    /// <returns><see langword="true"/> when it was a child of this panel.</returns>
    bool Remove(IElement child);
}
