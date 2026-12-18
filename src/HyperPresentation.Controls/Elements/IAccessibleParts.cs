// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// An element drawn as one box that a screen reader can still read part by part, such as the days of a calendar. The accessibility
/// tree makes a child node for each part when a reader asks for the tree, never while the element draws.
/// </summary>
public interface IAccessibleParts : IElement
{
    /// <summary>Gets the number of parts.</summary>
    int PartCount { get; }

    /// <summary>Gets the role every part has.</summary>
    AccessibleRole PartRole { get; }

    /// <summary>Gets the part the keyboard is on, or -1 when it is on none.</summary>
    int FocusedPart { get; }

    /// <summary>Describes a part.</summary>
    /// <param name="look">The look, which gives the part's box.</param>
    /// <param name="index">The part, from 0 to one less than <see cref="PartCount"/>.</param>
    /// <returns>The part as a reader reads it.</returns>
    AccessiblePart DescribePart(ControlLook look, int index);

    /// <summary>Finds the part under a point.</summary>
    /// <param name="look">The look.</param>
    /// <param name="x">The point's x, in window pixels.</param>
    /// <param name="y">The point's y, in window pixels.</param>
    /// <returns>The part, or -1.</returns>
    int PartAt(ControlLook look, double x, double y);

    /// <summary>Does what choosing a part does.</summary>
    /// <param name="host">The host the element is in.</param>
    /// <param name="index">The part.</param>
    /// <returns><see langword="true"/> when the part took the choice.</returns>
    bool ChoosePart(ElementHost host, int index);

    /// <summary>Opens or closes a part that holds others, such as a tree's item.</summary>
    /// <param name="index">The part.</param>
    /// <param name="expanded">Whether to open it.</param>
    /// <returns><see langword="true"/> when the part could be opened or closed.</returns>
    bool ExpandPart(int index, bool expanded) => false;

    /// <summary>Moves the keyboard to a part.</summary>
    /// <param name="index">The part.</param>
    /// <returns><see langword="true"/> when there is such a part.</returns>
    bool FocusPart(int index);
}
