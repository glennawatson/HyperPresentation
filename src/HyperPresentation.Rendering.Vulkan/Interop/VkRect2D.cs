// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>
/// Vulkan's <c>VkRect2D</c>, a rectangle of pixels. Its fields lie in memory as the C structure's do, so a call takes it by reference.
/// </summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Width">The width in pixels.</param>
/// <param name="Height">The height in pixels.</param>
[StructLayout(LayoutKind.Sequential)]
[DebuggerDisplay("VkRect2D")]
public readonly record struct VkRect2D(
    int X,
    int Y,
    uint Width,
    uint Height);
