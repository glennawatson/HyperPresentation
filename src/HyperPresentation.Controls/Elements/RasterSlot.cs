// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs.Imaging;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The picture an element draws once and shows every frame: one surface, made again only when its size or backend changes, and
/// written again only when the element's data or colours change, so a frame that changes neither costs one blit.
/// </summary>
[DebuggerDisplay("RasterSlot: {Surface} version {_version}")]
public sealed class RasterSlot : IDisposable
{
    /// <summary>The longest side of a surface in pixels; a drawing in a box larger than any screen is not made.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int LargestSide = 4096;

    /// <summary>The backend the surface was made for.</summary>
    private IRenderSurfaceFactory? _maker;

    /// <summary>The data version the surface holds.</summary>
    private int _version = -1;

    /// <summary>The colours the surface was written in.</summary>
    private uint _key;

    /// <summary>Gets the outline the picture is filled from, kept so drawing again makes no new path.</summary>
    public ImagePath Path { get; } = new();

    /// <summary>Gets a second path, for a picture drawn from the outline of the first.</summary>
    public ImagePath Outline { get; } = new();

    /// <summary>Gets the surface, or <see langword="null"/> before the first <see cref="Prepare"/>.</summary>
    public IRenderSurface? Surface { get; private set; }

    /// <summary>Gets the whole pixels of a length, held to the largest surface.</summary>
    /// <param name="length">The length in device pixels.</param>
    /// <returns>The pixels, from 0.</returns>
    public static int PixelsOf(double length) => (int)Math.Clamp(Math.Floor(double.IsNaN(length) ? 0 : length), 0, LargestSide);

    /// <summary>Lets the surface go.</summary>
    public void Dispose()
    {
        Surface?.Dispose();
        Surface = null;
        _maker = null;
        _version = -1;
    }

    /// <summary>Gets the surface for a size, made again when the size or backend changed, and says whether it must be written.</summary>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="version">The version of the data to draw.</param>
    /// <param name="key">What the colours were made from.</param>
    /// <param name="stale">Whether the surface holds an older picture.</param>
    /// <returns>The surface.</returns>
    public IRenderSurface Prepare(IRenderSurfaceFactory maker, int width, int height, int version, uint key, out bool stale)
    {
        var surface = Surface;
        if (surface is null || !ReferenceEquals(_maker, maker) || surface.Width != width || surface.Height != height)
        {
            surface?.Dispose();
            surface = maker.Create(width, height);
            Surface = surface;
            _maker = maker;
            _version = -1;
        }

        stale = _version != version || _key != key;
        _version = version;
        _key = key;
        return surface;
    }
}
