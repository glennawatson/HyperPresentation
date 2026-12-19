// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>An instance and the Vulkan version it was made for.</summary>
/// <param name="Owner">The handle that owns the instance.</param>
/// <param name="ApiVersion">The Vulkan version.</param>
internal readonly record struct VulkanInstance(VulkanInstanceHandle Owner, uint ApiVersion);
