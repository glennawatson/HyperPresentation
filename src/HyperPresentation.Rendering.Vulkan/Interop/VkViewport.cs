// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// Vulkan's <c>VkViewport</c>, a viewport: the part of the frame a draw maps onto. Its fields lie in memory as the C structure's do, so a call takes it by reference.
/// </summary>
/// <param name="X">The left edge in pixels.</param>
/// <param name="Y">The top edge in pixels.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
/// <param name="MinDepth">The nearest depth.</param>
/// <param name="MaxDepth">The farthest depth.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("VkViewport")]
public readonly record struct VkViewport(
    float X,
    float Y,
    float Width,
    float Height,
    float MinDepth,
    float MaxDepth);
