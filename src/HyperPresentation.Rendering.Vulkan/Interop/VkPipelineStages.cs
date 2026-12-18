// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>The pipeline stages a barrier waits for or blocks: Vulkan's <c>VkPipelineStageFlagBits</c>, for the stages the compositor uses.</summary>
[Flags]
public enum VkPipelineStages : uint
{
    /// <summary>No stage.</summary>
    None = 0,

    /// <summary>The top of the pipe, before any work.</summary>
    TopOfPipe = 1 << 0,

    /// <summary>The fragment shaders.</summary>
    FragmentShader = 1 << 7,

    /// <summary>The colour attachment output.</summary>
    ColorAttachmentOutput = 1 << 10,

    /// <summary>The transfer commands, such as copies and blits.</summary>
    Transfer = 1 << 12,

    /// <summary>The bottom of the pipe, after all work.</summary>
    BottomOfPipe = 1 << 13,
}
