// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan.Interop;

/// <summary>How pixels are picked when an image is scaled: Vulkan's <c>VkFilter</c>.</summary>
public enum VkFilter : uint
{
    /// <summary>The nearest pixel.</summary>
    Nearest = 0,

    /// <summary>A blend of the pixels around the point.</summary>
    Linear = 1,
}
