// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Concurrent;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The GPU objects of a tile, which change together so the tile always shows one consistent set.</summary>
/// <param name="Image">The GPU image.</param>
/// <param name="NearestSet">The descriptor set that samples the image with the nearest filter.</param>
/// <param name="LinearSet">The descriptor set that samples the image with the linear filter.</param>
/// <param name="Retired">The queue of the backend that made them.</param>
internal sealed record TileResources(VulkanImage Image, ulong NearestSet, ulong LinearSet, ConcurrentQueue<VulkanRetired> Retired);
