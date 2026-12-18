// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// Vulkan's <c>VkImageBlit</c>, a scaled copy of a region of one image into a region of another. Its fields lie in memory as the C structure's do, so a call takes it by reference.
/// </summary>
/// <param name="SourceAspectMask">The source image aspects.</param>
/// <param name="SourceMipLevel">The source mip level.</param>
/// <param name="SourceBaseArrayLayer">The first source layer.</param>
/// <param name="SourceLayerCount">The number of source layers.</param>
/// <param name="SourceMinX">The left edge of the source region.</param>
/// <param name="SourceMinY">The top edge of the source region.</param>
/// <param name="SourceMinZ">The front of the source region.</param>
/// <param name="SourceMaxX">The right edge of the source region.</param>
/// <param name="SourceMaxY">The bottom edge of the source region.</param>
/// <param name="SourceMaxZ">The back of the source region.</param>
/// <param name="DestinationAspectMask">The destination image aspects.</param>
/// <param name="DestinationMipLevel">The destination mip level.</param>
/// <param name="DestinationBaseArrayLayer">The first destination layer.</param>
/// <param name="DestinationLayerCount">The number of destination layers.</param>
/// <param name="DestinationMinX">The left edge of the destination region.</param>
/// <param name="DestinationMinY">The top edge of the destination region.</param>
/// <param name="DestinationMinZ">The front of the destination region.</param>
/// <param name="DestinationMaxX">The right edge of the destination region.</param>
/// <param name="DestinationMaxY">The bottom edge of the destination region.</param>
/// <param name="DestinationMaxZ">The back of the destination region.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("VkImageBlit")]
public readonly record struct VkImageBlit(
    uint SourceAspectMask,
    uint SourceMipLevel,
    uint SourceBaseArrayLayer,
    uint SourceLayerCount,
    int SourceMinX,
    int SourceMinY,
    int SourceMinZ,
    int SourceMaxX,
    int SourceMaxY,
    int SourceMaxZ,
    uint DestinationAspectMask,
    uint DestinationMipLevel,
    uint DestinationBaseArrayLayer,
    uint DestinationLayerCount,
    int DestinationMinX,
    int DestinationMinY,
    int DestinationMinZ,
    int DestinationMaxX,
    int DestinationMaxY,
    int DestinationMaxZ);
