// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>The shader stages that read a resource: Vulkan's <c>VkShaderStageFlagBits</c>, for the stages the compositor uses.</summary>
[Flags]
public enum VkShaderStages : uint
{
    /// <summary>No stage.</summary>
    None = 0,

    /// <summary>The vertex shader.</summary>
    Vertex = 1 << 0,

    /// <summary>The fragment shader.</summary>
    Fragment = 1 << 4,
}
