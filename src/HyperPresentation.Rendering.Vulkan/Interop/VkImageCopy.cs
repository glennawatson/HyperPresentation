// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// Vulkan's <c>VkImageCopy</c>, a copy of a region of one image into another. Its fields lie in memory as the C structure's do, so a call takes it by reference.
/// </summary>
/// <param name="SourceAspectMask">The source image aspects.</param>
/// <param name="SourceMipLevel">The source mip level.</param>
/// <param name="SourceBaseArrayLayer">The first source layer.</param>
/// <param name="SourceLayerCount">The number of source layers.</param>
/// <param name="SourceX">The left edge of the source region.</param>
/// <param name="SourceY">The top edge of the source region.</param>
/// <param name="SourceZ">The front of the source region.</param>
/// <param name="DestinationAspectMask">The destination image aspects.</param>
/// <param name="DestinationMipLevel">The destination mip level.</param>
/// <param name="DestinationBaseArrayLayer">The first destination layer.</param>
/// <param name="DestinationLayerCount">The number of destination layers.</param>
/// <param name="DestinationX">The left edge of the destination region.</param>
/// <param name="DestinationY">The top edge of the destination region.</param>
/// <param name="DestinationZ">The front of the destination region.</param>
/// <param name="Width">The width of the region.</param>
/// <param name="Height">The height of the region.</param>
/// <param name="Depth">The depth of the region.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("VkImageCopy")]
public readonly record struct VkImageCopy(
    uint SourceAspectMask,
    uint SourceMipLevel,
    uint SourceBaseArrayLayer,
    uint SourceLayerCount,
    int SourceX,
    int SourceY,
    int SourceZ,
    uint DestinationAspectMask,
    uint DestinationMipLevel,
    uint DestinationBaseArrayLayer,
    uint DestinationLayerCount,
    int DestinationX,
    int DestinationY,
    int DestinationZ,
    uint Width,
    uint Height,
    uint Depth);
