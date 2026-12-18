// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>How the commands of a subpass are provided: Vulkan's <c>VkSubpassContents</c>.</summary>
public enum VkSubpassContents : uint
{
    /// <summary>The commands are recorded in the primary command buffer.</summary>
    Inline = 0,

    /// <summary>The commands come from secondary command buffers.</summary>
    SecondaryCommandBuffers = 1,
}
