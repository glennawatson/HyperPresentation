// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>What making one image shared as a dmabuf needs: the GPU, the calls that make and share it, and its size.</summary>
/// <param name="Context">The Vulkan context.</param>
/// <param name="Calls">The GPU calls that create and share the image.</param>
/// <param name="Width">The image's width.</param>
/// <param name="Height">The image's height.</param>
[DebuggerDisplay("DmabufRequest {Width} x {Height}")]
public readonly record struct DmabufRequest(VulkanContext Context, IDmabufCalls Calls, int Width, int Height);
