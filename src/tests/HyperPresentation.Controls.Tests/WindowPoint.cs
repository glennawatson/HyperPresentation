// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Tests;

/// <summary>A point in a window, such as the middle of a swatch, for the tests that press and drag on an element.</summary>
/// <param name="X">The distance across.</param>
/// <param name="Y">The distance down.</param>
internal readonly record struct WindowPoint(double X, double Y)
{
    /// <summary>The share of a box that is its middle, across or down.</summary>
    internal const double Half = 0.5;

    /// <summary>The share of a box that is a quarter of the way, across or down.</summary>
    internal const double Quarter = 0.25;

    /// <summary>Gets the middle of a box.</summary>
    /// <param name="box">The box.</param>
    /// <returns>The point.</returns>
    internal static WindowPoint MiddleOf(in LayoutRect box) => At(box, Half, Half);

    /// <summary>Gets a point in a box by how far across and down it is.</summary>
    /// <param name="box">The box.</param>
    /// <param name="across">The share of the width, from 0 to 1.</param>
    /// <param name="down">The share of the height, from 0 to 1.</param>
    /// <returns>The point.</returns>
    internal static WindowPoint At(in LayoutRect box, double across, double down) => new(box.X + (box.Width * across), box.Y + (box.Height * down));
}
