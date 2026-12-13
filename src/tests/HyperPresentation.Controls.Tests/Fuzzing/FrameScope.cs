// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// A CPU frame a generated call draws into: its pass, its shape cache, looks built around them and surfaces made on its backend, all
/// let go when the call ends.
/// </summary>
internal sealed class FrameScope : IDisposable
{
    /// <summary>The side of the frame drawn into.</summary>
    private const int FrameSide = 48;

    /// <summary>The frame.</summary>
    private readonly CpuFrame _frame = new(FrameSide, FrameSide);

    /// <summary>The surfaces made for the call, let go with the frame.</summary>
    private readonly List<IRenderSurface> _surfaces = [];

    /// <summary>Initializes a new instance of the <see cref="FrameScope"/> class.</summary>
    internal FrameScope() => Pass = _frame.Backend.BeginFrame();

    /// <summary>Gets the frame's pass.</summary>
    internal IFramePass Pass { get; }

    /// <summary>Gets the frame's shape cache.</summary>
    internal ShapeCache Shapes => _frame.Shapes;

    /// <inheritdoc/>
    public void Dispose()
    {
        Pass.Dispose();
        foreach (var surface in _surfaces)
        {
            surface.Dispose();
        }

        _frame.Dispose();
    }

    /// <summary>Builds a look around the frame.</summary>
    /// <param name="palette">The colours.</param>
    /// <param name="holdStill">Whether moving pictures hold still.</param>
    /// <returns>The look.</returns>
    internal ControlLook Look(ControlPalette palette, bool holdStill) =>
        new(palette, ControlMetrics.Default, _frame.Shapes, new BlockTextPainter()) { ReduceMotion = holdStill };

    /// <summary>Makes a surface on the frame's backend, let go of with the frame.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The surface.</returns>
    internal IRenderSurface Surface(int width, int height)
    {
        var surface = _frame.Shapes.Surfaces.Create(width, height);
        _surfaces.Add(surface);
        return surface;
    }
}
