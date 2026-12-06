// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Text;

/// <summary>Rasterizes directed, closed outlines using nonzero winding and reuses its scratch storage between calls on one thread.</summary>
[DebuggerDisplay("OutlineRasterizer: {_coverage.Width} x {_coverage.Height}")]
public sealed class OutlineRasterizer
{
    /// <summary>The scratch storage, kept at the largest size used so far.</summary>
    private readonly CoverageBuffer _coverage = new();

    /// <summary>Replaces the pixels of an existing surface with a colored outline and a transparent background.</summary>
    /// <param name="surface">The destination, owned by the caller.</param>
    /// <param name="edges">The finite edges of the closed contours. Reverse the winding of holes.</param>
    /// <param name="color">The straight-alpha color as 0xAARRGGBB. The output is premultiplied BGRA.</param>
    /// <returns>Whether the surface accepted the pixels.</returns>
    public bool WriteSurface(IRenderSurface surface, ReadOnlySpan<OutlineEdge> edges, uint color)
    {
        ArgumentNullException.ThrowIfNull(surface);
        Rasterize(edges, surface.Width, surface.Height);
        return surface.Write(new CoverageInk(_coverage, color), CoveragePixels.Write);
    }

    /// <summary>Writes one coverage byte per pixel, leaving row padding untouched.</summary>
    /// <param name="edges">The finite edges of the closed contours. Reverse the winding of holes.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="destination">Receives coverage from 0 for empty to 255 for full.</param>
    /// <param name="stride">The number of bytes between row starts, at least the width.</param>
    /// <exception cref="ArgumentException">The destination cannot hold all rows.</exception>
    public void WriteMask(ReadOnlySpan<OutlineEdge> edges, int width, int height, Span<byte> destination, int stride)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfLessThan(stride, width);
        if (((long)(height - 1) * stride) + width > destination.Length)
        {
            throw new ArgumentException("The destination cannot hold all mask rows.", nameof(destination));
        }

        Rasterize(edges, width, height);
        for (var y = 0; y < height; y++)
        {
            _coverage.ReadRow(y, destination.Slice(y * stride, width));
        }
    }

    /// <summary>Gets whether a coordinate needs widened arithmetic before clipping.</summary>
    /// <param name="coordinate">The coordinate in pixels.</param>
    /// <returns>Whether the coordinate cannot be represented as a signed pixel index.</returns>
    private static bool OutsidePixelRange(float coordinate) => coordinate >= int.MaxValue || coordinate <= int.MinValue;

    /// <summary>Clears the scratch buffer and adds each directed edge.</summary>
    /// <param name="edges">The outline edges.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private void Rasterize(ReadOnlySpan<OutlineEdge> edges, int width, int height)
    {
        _coverage.Reset(width, height);
        foreach (ref readonly var edge in edges)
        {
            AddEdge(edge);
        }
    }

    /// <summary>Adds one checked edge, widening extreme coordinates before clipping them.</summary>
    /// <param name="edge">The edge.</param>
    /// <exception cref="ArgumentException">An edge coordinate is not finite.</exception>
    private void AddEdge(in OutlineEdge edge)
    {
        if (!float.IsFinite(edge.FromX) || !float.IsFinite(edge.FromY) || !float.IsFinite(edge.ToX) || !float.IsFinite(edge.ToY))
        {
            throw new ArgumentException("Outline coordinates must be finite.", nameof(edge));
        }

        if (OutsidePixelRange(edge.FromX) || OutsidePixelRange(edge.FromY) || OutsidePixelRange(edge.ToX) || OutsidePixelRange(edge.ToY))
        {
            _coverage.WideLine(edge.FromX, edge.FromY, edge.ToX, edge.ToY);
            return;
        }

        _coverage.Line(edge.FromX, edge.FromY, edge.ToX, edge.ToY);
    }
}
