// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Rendering.Web;

/// <summary>
/// Makes the tiles of the browser backend. A tile gets its texture from whichever backend first draws it. Text asks the factory
/// to fill glyph outlines, which it passes to its device: a page fills outlines far faster than the program's interpreted code.
/// </summary>
/// <param name="filler">What fills outlines for the device, or <see langword="null"/> for a device that leaves it to the caller.</param>
[DebuggerDisplay("WebSurfaceFactory")]
public sealed class WebSurfaceFactory(ICoverageFiller? filler) : IRenderSurfaceFactory, ICoverageFiller
{
    /// <summary>Initializes a new instance of the <see cref="WebSurfaceFactory"/> class that fills no outlines.</summary>
    public WebSurfaceFactory()
        : this(null)
    {
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IRenderSurface Create(int width, int height) => new WebTileSurface(width, height);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool TryFill(ReadOnlySpan<float> edges, float shiftX, float shiftY, int width, int height, Span<byte> coverage) =>
        filler?.TryFill(edges, shiftX, shiftY, width, height, coverage) == true;
}
