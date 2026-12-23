// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Browser;

/// <summary>The size of a canvas and the scale of the display it is on.</summary>
/// <param name="Size">The size of the canvas's frame in device pixels.</param>
/// <param name="Scale">The device pixels per CSS pixel.</param>
[DebuggerDisplay("BrowserMetrics: {Size} at {Scale}")]
public readonly record struct BrowserMetrics(SurfaceSize Size, double Scale)
{
    /// <summary>Reads the three numbers the page writes: width, height and scale.</summary>
    /// <param name="width">The width in device pixels.</param>
    /// <param name="height">The height in device pixels.</param>
    /// <param name="scale">The device pixels per CSS pixel.</param>
    /// <returns>The metrics, with a size of at least one pixel and a scale of 1 where the page gave none.</returns>
    public static BrowserMetrics From(double width, double height, double scale) => new(
        new(Math.Max(1, (int)width), Math.Max(1, (int)height)),
        scale > 0 && double.IsFinite(scale) ? scale : 1);
}
