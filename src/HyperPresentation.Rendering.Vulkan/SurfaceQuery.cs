// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>A surface to ask about.</summary>
/// <param name="Context">The Vulkan context.</param>
/// <param name="Surface">The surface.</param>
internal readonly record struct SurfaceQuery(VulkanContext Context, ulong Surface);
