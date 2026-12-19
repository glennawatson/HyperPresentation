// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan.Interop;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Works out what a swapchain needs from the driver's answers about a surface, failed ones included.</summary>
internal static class VulkanSurfaceAnswers
{
    /// <summary>The most surface formats read from the driver.</summary>
    private const int MaxFormats = 64;

    /// <summary>Works out a swapchain's settings from a capabilities query.</summary>
    /// <param name="queried">The VkResult of the query.</param>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR it filled.</param>
    /// <param name="width">The width the window asked for.</param>
    /// <param name="height">The height the window asked for.</param>
    /// <returns>The settings, or <see langword="null"/> when the query failed or the surface cannot have a swapchain.</returns>
    /// <remarks>Internal so the tests can reach SettingsFrom without a driver that fails.</remarks>
    internal static SwapchainSettings? SettingsFrom(int queried, ReadOnlySpan<byte> capabilities, int width, int height) =>
        queried == VkConstants.Success ? VulkanSwapchain.ChooseSettings(capabilities, width, height) : null;

    /// <summary>Tells whether a swapchain has to be made again, taking a failed capabilities query as a reason to.</summary>
    /// <param name="queried">The VkResult of the query.</param>
    /// <param name="result">The VkResult of presenting.</param>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR the query filled.</param>
    /// <param name="images">The size of the swapchain's images.</param>
    /// <returns>Whether it has to.</returns>
    /// <remarks>Internal so the tests can reach RebuildFrom without a driver that fails.</remarks>
    internal static bool RebuildFrom(int queried, int result, ReadOnlySpan<byte> capabilities, SurfaceSize images) =>
        queried != VkConstants.Success || VulkanSwapchain.NeedsRebuild(result, capabilities, images.Width, images.Height);

    /// <summary>Reads the formats a surface offers and picks one.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface.</param>
    /// <returns>The format and its colour space.</returns>
    internal static SurfaceFormat ReadFormat(VulkanContext context, ulong surface)
    {
        var count = (uint)MaxFormats;
        Span<byte> formats = stackalloc byte[MaxFormats * VulkanSwapchain.SurfaceFormatSize];
        _ = NativeMethods.GetSurfaceFormats(context.PhysicalDevice, surface, ref count, formats);
        return VulkanSwapchain.ChooseSurfaceFormat(formats[..((int)Math.Min(count, MaxFormats) * VulkanSwapchain.SurfaceFormatSize)]);
    }
}
