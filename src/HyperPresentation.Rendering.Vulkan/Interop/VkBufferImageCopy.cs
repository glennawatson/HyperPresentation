// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// Vulkan's <c>VkBufferImageCopy</c>, a copy between a buffer and a region of an image. Its fields lie in memory as the C structure's do, so a call takes it by reference.
/// </summary>
/// <param name="BufferOffset">The offset of the pixels in the buffer.</param>
/// <param name="BufferRowLength">The buffer's row length in pixels, or 0 for tightly packed.</param>
/// <param name="BufferImageHeight">The buffer's image height in rows, or 0 for tightly packed.</param>
/// <param name="AspectMask">The image aspects copied.</param>
/// <param name="MipLevel">The mip level copied.</param>
/// <param name="BaseArrayLayer">The first layer copied.</param>
/// <param name="LayerCount">The number of layers copied.</param>
/// <param name="OffsetX">The left edge of the region.</param>
/// <param name="OffsetY">The top edge of the region.</param>
/// <param name="OffsetZ">The front of the region.</param>
/// <param name="Width">The width of the region.</param>
/// <param name="Height">The height of the region.</param>
/// <param name="Depth">The depth of the region.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("VkBufferImageCopy")]
public readonly record struct VkBufferImageCopy(
    ulong BufferOffset,
    uint BufferRowLength,
    uint BufferImageHeight,
    uint AspectMask,
    uint MipLevel,
    uint BaseArrayLayer,
    uint LayerCount,
    int OffsetX,
    int OffsetY,
    int OffsetZ,
    uint Width,
    uint Height,
    uint Depth);
