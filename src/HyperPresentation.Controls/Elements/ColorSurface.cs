// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A surface a colour chooser draws once and shows every frame: it is made again only when the size or the backend changes, and
/// filled again only when the key of what it shows changes, so a still chooser costs one blit and no allocation.
/// </summary>
[DebuggerDisplay("ColorSurface: {_surface}")]
public sealed class ColorSurface : IDisposable
{
    /// <summary>The surface, or <see langword="null"/> before the first draw.</summary>
    private IRenderSurface? _surface;

    /// <summary>The backend the surface was made for.</summary>
    private IRenderSurfaceFactory? _maker;

    /// <summary>What the surface was last filled for.</summary>
    private uint _key;

    /// <summary>Whether the surface holds a fill for <see cref="_key"/>.</summary>
    private bool _filled;

    /// <inheritdoc/>
    public void Dispose()
    {
        _surface?.Dispose();
        _surface = null;
        _filled = false;
    }

    /// <summary>Makes the next ask fill the surface again, as when what it shows has changed in a way its key does not tell.</summary>
    public void Reset() => _filled = false;

    /// <summary>Gets the surface, made or filled again when its size, backend or key changed.</summary>
    /// <typeparam name="TState">What the writer needs to fill the surface.</typeparam>
    /// <param name="maker">The backend's surfaces.</param>
    /// <param name="width">The width in pixels.</param>
    /// <param name="height">The height in pixels.</param>
    /// <param name="key">What the fill shows, which changes when the fill must be done again.</param>
    /// <param name="state">The state handed to the writer.</param>
    /// <param name="writer">Fills the surface.</param>
    /// <returns>The surface.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="maker"/> or <paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="width"/> or <paramref name="height"/> is not above zero.</exception>
    public IRenderSurface Get<TState>(
        IRenderSurfaceFactory maker,
        [Range(1, int.MaxValue)] int width,
        [Range(1, int.MaxValue)] int height,
        uint key,
        in TState state,
        SurfaceWriter<TState> writer)
    {
        ArgumentNullException.ThrowIfNull(maker);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        var surface = _surface;
        if (surface is null || !ReferenceEquals(_maker, maker) || surface.Width != width || surface.Height != height)
        {
            surface?.Dispose();
            surface = maker.Create(width, height);
            _surface = surface;
            _maker = maker;
            _filled = false;
        }

        if (!_filled || _key != key)
        {
            _ = surface.Write(state, writer);
            _key = key;
            _filled = true;
        }

        return surface;
    }
}
