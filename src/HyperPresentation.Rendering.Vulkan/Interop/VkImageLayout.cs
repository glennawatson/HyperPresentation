// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>How the GPU lays out an image's memory for its current use: Vulkan's <c>VkImageLayout</c>, for the layouts the compositor uses.</summary>
public enum VkImageLayout : uint
{
    /// <summary>The contents are undefined, so a change from this layout discards them.</summary>
    Undefined = 0,

    /// <summary>Any use of the image is allowed, at some cost in speed.</summary>
    General = 1,

    /// <summary>The image is a colour attachment.</summary>
    ColorAttachment = 2,

    /// <summary>The image is read by shaders only.</summary>
    ShaderReadOnly = 5,

    /// <summary>The image is the source of a copy.</summary>
    TransferSource = 6,

    /// <summary>The image is the destination of a copy.</summary>
    TransferDestination = 7,

    /// <summary>A swapchain image is ready to be presented.</summary>
    PresentSource = 1_000_001_002,
}
