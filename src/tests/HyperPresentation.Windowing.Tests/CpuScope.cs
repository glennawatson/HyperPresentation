// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Cpu;

namespace HyperPresentation.Windowing.Tests;

/// <summary>A small CPU backend a generated call draws into, and the surfaces made for the call, all let go when the call ends.</summary>
internal sealed class CpuScope : IDisposable
{
    /// <summary>The side of the backend's frame.</summary>
    private const int FrameSide = 32;

    /// <summary>The surfaces made for the call.</summary>
    private readonly List<CpuPixelSurface> _surfaces = [];

    /// <summary>Initializes a new instance of the <see cref="CpuScope"/> class.</summary>
    internal CpuScope()
    {
        Backend = new(static (_, _, _) => { });
        Backend.Resize(new(FrameSide, FrameSide));
    }

    /// <summary>Gets the backend.</summary>
    internal CpuRenderBackend Backend { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        foreach (var surface in _surfaces)
        {
            surface.Dispose();
        }

        Backend.Dispose();
    }

    /// <summary>Makes a surface, let go of with the backend.</summary>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <returns>The surface.</returns>
    internal CpuPixelSurface Surface(int width, int height)
    {
        var surface = new CpuPixelSurface(width, height);
        _surfaces.Add(surface);
        return surface;
    }
}
