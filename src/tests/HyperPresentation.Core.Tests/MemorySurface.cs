// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Core.Tests;

/// <summary>A render surface whose pixels are an array, which the tests of the render surface contracts run on.</summary>
/// <param name="width">The width in pixels.</param>
/// <param name="height">The height in pixels.</param>
internal sealed class MemorySurface(int width, int height) : IRenderSurface
{
    /// <summary>The bytes of one pixel.</summary>
    internal const int PixelBytes = 4;

    /// <summary>The pixels.</summary>
    private readonly byte[] _pixels = new byte[width * height * PixelBytes];

    /// <inheritdoc/>
    public int Width { get; } = width;

    /// <inheritdoc/>
    public int Height { get; } = height;

    /// <inheritdoc/>
    public long ByteSize => _pixels.Length;

    /// <inheritdoc/>
    public bool Write<TState>(in TState state, SurfaceWriter<TState> writer) => writer(new(_pixels, Width, Height, Width * PixelBytes), in state);

    /// <inheritdoc/>
    public void Dispose()
    {
        // The pixels are an array, which the collector reclaims.
    }
}
