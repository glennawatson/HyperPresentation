// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>What a context is made for.</summary>
/// <param name="InstanceVersion">The Vulkan version the instance was made for.</param>
/// <param name="Surface">The window system whose surface extensions the instance has.</param>
internal readonly record struct ContextRequest(uint InstanceVersion, VulkanSurfaceKind Surface);
