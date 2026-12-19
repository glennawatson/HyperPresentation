// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>One drawing operation of a frame, kept until the frame ends so every upload happens before the render pass starts.</summary>
/// <param name="Kind">What to draw.</param>
/// <param name="Tile">The tile, for a tile draw.</param>
/// <param name="X">The left edge in pixels.</param>
/// <param name="Y">The top edge in pixels.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="Color">The colour, for a clear or fill.</param>
/// <param name="Smooth">Whether a tile is sampled smoothly.</param>
[DebuggerDisplay("VulkanDrawOp {Kind}")]
public readonly record struct VulkanDrawOp(VulkanDrawKind Kind, VulkanTileSurface? Tile, float X, float Y, float Width, float Height, VulkanColor Color, bool Smooth)
{
    /// <summary>Tells whether another operation is the same operation, comparing each field directly.</summary>
    /// <param name="other">The other operation.</param>
    /// <returns><see langword="true"/> when every field is the same.</returns>
    /// <remarks>The bits of the numbers are compared, which is stricter than equality, so a frame is only kept when nothing could differ.</remarks>
    public bool Equals(VulkanDrawOp other) => SameShape(other) && SameColor(other);

    /// <summary>Gets a hash that agrees with <see cref="Equals(VulkanDrawOp)"/>.</summary>
    /// <returns>The hash.</returns>
    public override int GetHashCode() => HashCode.Combine(Kind, Tile, X, Y, Smooth);

    /// <summary>Tells whether another operation is the same kind of draw, of the same tile, in the same place.</summary>
    /// <param name="other">The other operation.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    private bool SameShape(in VulkanDrawOp other) =>
        Kind == other.Kind
        && Smooth == other.Smooth
        && ReferenceEquals(Tile, other.Tile)
        && VulkanDrawOpBits.Same(X, other.X)
        && VulkanDrawOpBits.Same(Y, other.Y)
        && VulkanDrawOpBits.Same(Width, other.Width)
        && VulkanDrawOpBits.Same(Height, other.Height);

    /// <summary>Tells whether another operation has the same colour.</summary>
    /// <param name="other">The other operation.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    private bool SameColor(in VulkanDrawOp other) =>
        VulkanDrawOpBits.Same(Color.Red, other.Color.Red)
        && VulkanDrawOpBits.Same(Color.Green, other.Color.Green)
        && VulkanDrawOpBits.Same(Color.Blue, other.Color.Blue)
        && VulkanDrawOpBits.Same(Color.Alpha, other.Color.Alpha);
}
