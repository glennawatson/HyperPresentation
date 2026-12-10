// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>The GPU objects of a disposed tile, kept until the frame that may still use them has finished.</summary>
/// <param name="Image">The tile image. A tile that never reached the GPU has nothing to free and is not retired.</param>
/// <param name="NearestSet">The descriptor set with the nearest sampler, or zero.</param>
/// <param name="LinearSet">The descriptor set with the linear sampler, or zero.</param>
[DebuggerDisplay("VulkanRetired {Image}")]
internal readonly record struct VulkanRetired(VulkanImage Image, ulong NearestSet, ulong LinearSet);
