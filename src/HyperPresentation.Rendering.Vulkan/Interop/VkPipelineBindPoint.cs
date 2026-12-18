// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>The kind of pipeline a bind command binds: Vulkan's <c>VkPipelineBindPoint</c>.</summary>
public enum VkPipelineBindPoint : uint
{
    /// <summary>A graphics pipeline.</summary>
    Graphics = 0,

    /// <summary>A compute pipeline.</summary>
    Compute = 1,
}
