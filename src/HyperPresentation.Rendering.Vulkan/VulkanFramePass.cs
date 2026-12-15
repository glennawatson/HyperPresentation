// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Collects the drawing of one frame and runs it on the GPU when disposed.</summary>
/// <param name="owner">The backend that owns the GPU objects.</param>
[DebuggerDisplay("VulkanFramePass: {Size}")]
public sealed class VulkanFramePass(VulkanRenderBackend owner) : IFramePass
{
    /// <summary>The alpha of a colour that is fully opaque.</summary>
    private const uint OpaqueAlpha = 255;

    /// <summary>The bit shift of the alpha channel in 0xAARRGGBB.</summary>
    private const int AlphaShift = 24;

    /// <summary>The mask of the red, green and blue bits of a colour.</summary>
    private const uint ColorMask = 0x00FFFFFF;

    /// <summary>How much the open layer counts, out of 255, or <see langword="null"/> when no layer is open.</summary>
    private uint? _layerAlpha;

    /// <inheritdoc/>
    public SurfaceSize Size => owner.Size;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Clear(uint argb) => owner.Record(new(VulkanDrawKind.Clear, null, 0, 0, 0, 0, VulkanColor.FromArgb(argb), false));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void FillRect(in LayoutRect area, uint argb) =>
        owner.Record(new(VulkanDrawKind.Fill, null, (float)area.X, (float)area.Y, (float)area.Width, (float)area.Height, VulkanColor.FromArgb(argb), false));

    /// <inheritdoc/>
    public void DrawSurface(IRenderSurface surface, in LayoutRect destination, bool smooth)
    {
        if (surface is not VulkanTileSurface tile)
        {
            throw new ArgumentException("The surface was not made by the Vulkan backend.", nameof(surface));
        }

        // The tile shader multiplies the tile by this colour, and white leaves it as it is.
        var tint = VulkanColor.FromArgb((OpaqueAlpha << AlphaShift) | ColorMask);
        owner.Record(new(VulkanDrawKind.Tile, tile, (float)destination.X, (float)destination.Y, (float)destination.Width, (float)destination.Height, tint, smooth));
    }

    /// <inheritdoc/>
    public void SetOpacity(double opacity)
    {
        EndLayer();
        if (opacity >= 1)
        {
            return;
        }

        _layerAlpha = (uint)Math.Round(Math.Clamp(opacity, 0, 1) * OpaqueAlpha);
        owner.Record(new(VulkanDrawKind.BeginLayer, null, 0, 0, 0, 0, default, false));
    }

    /// <inheritdoc/>
    public void SetClip(in LayoutRect area)
    {
        var size = owner.Size;
        var pixels = PixelClip.Of(area, size.Width, size.Height);
        owner.Record(new(VulkanDrawKind.Clip, null, pixels.Left, pixels.Top, pixels.Width, pixels.Height, default, false));
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void ClearClip() => owner.Record(new(VulkanDrawKind.Unclip, null, 0, 0, 0, 0, default, false));

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose()
    {
        // A layer left open ends with the frame, so the next frame starts opaque.
        EndLayer();
        owner.Present();
    }

    /// <summary>Records the end of the layer that is open, if one is, which draws it over the frame at its opacity.</summary>
    private void EndLayer()
    {
        if (_layerAlpha is not { } alpha)
        {
            return;
        }

        _layerAlpha = null;

        // The layer is premultiplied, so white at the layer's alpha scales every channel of it by that alpha.
        owner.Record(new(VulkanDrawKind.EndLayer, null, 0, 0, 0, 0, VulkanColor.FromArgb((alpha << AlphaShift) | ColorMask), false));
    }
}
