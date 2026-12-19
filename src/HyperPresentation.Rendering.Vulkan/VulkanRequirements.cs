// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Checks that a device has the calls drawing needs.</summary>
internal static class VulkanRequirements
{
    /// <summary>Checks a device has the swapchain extension. The loader's swapchain exports jump through a table that holds nothing for a device without it.</summary>
    /// <param name="hasSwapchain">Whether the device was made with the swapchain extension.</param>
    /// <exception cref="PlatformNotSupportedException">The device has no swapchain extension.</exception>
    /// <remarks>Internal: tests call it with each answer, which a device made for the test cannot give.</remarks>
    internal static void RequireSwapchain(bool hasSwapchain)
    {
        if (!hasSwapchain)
        {
            throw new PlatformNotSupportedException("The Vulkan device has no swapchain extension.");
        }
    }
}
