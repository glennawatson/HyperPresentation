// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;

namespace HyperPresentation.Windowing.Rendering;

/// <summary>Collects the drawing of one frame and runs it on the GPU when disposed. A backend keeps one pass and hands it out for every frame.</summary>
/// <typeparam name="TTile">The backend's picture on the GPU.</typeparam>
/// <param name="owner">The backend that owns the GPU objects.</param>
[DebuggerDisplay("QuadFramePass: {Size}")]
public sealed class QuadFramePass<TTile>(IQuadFrameTarget<TTile> owner) : IFramePass
    where TTile : class, IRenderSurface
{
    /// <inheritdoc/>
    public SurfaceSize Size => owner.Size;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Clear(uint argb) => owner.Quads.AddClear(argb);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void FillRect(in LayoutRect area, uint argb) => owner.Quads.AddQuad(null, smooth: false, area, argb);

    /// <inheritdoc/>
    public void DrawSurface(IRenderSurface surface, in LayoutRect destination, bool smooth)
    {
        if (surface is not TTile tile)
        {
            throw new ArgumentException($"The surface is not a {typeof(TTile).Name} of this backend.", nameof(surface));
        }

        owner.Quads.AddQuad(tile, smooth, destination, uint.MaxValue);
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetClip(in LayoutRect area) => owner.Quads.SetClip(area);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ClearClip() => owner.Quads.ClearClip();

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void SetOpacity(double opacity) => owner.Quads.SetLayer(opacity, owner.Size);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => owner.Present();
}
