// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>What a swapchain is made with.</summary>
/// <param name="Width">The width of the images.</param>
/// <param name="Height">The height of the images.</param>
/// <param name="ImageCount">The number of images.</param>
/// <param name="Transform">The pre-transform, which is the surface's current one.</param>
/// <param name="CompositeAlpha">The composite alpha bit.</param>
/// <param name="Usage">The image usage bits.</param>
[DebuggerDisplay("SwapchainSettings {Width} x {Height}, {ImageCount} images")]
public readonly record struct SwapchainSettings(uint Width, uint Height, uint ImageCount, uint Transform, uint CompositeAlpha, uint Usage);
