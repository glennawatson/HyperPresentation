// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using HyperPresentation.Rendering.Vulkan.Interop;

namespace HyperPresentation.Rendering.Vulkan;

/// <summary>Reads what a window's surface allows, and decides when its images are made again.</summary>
internal static class VulkanSwapchainSettings
{
    /// <summary>The size of one side of an extent in the capabilities.</summary>
    private const int ExtentSideSize = 4;

    /// <summary>The size of VkFormatProperties.</summary>
    private const int FormatPropertiesSize = 12;

    /// <summary>Makes a swapchain again and asks it for an image.</summary>
    /// <param name="swapchain">The swapchain.</param>
    /// <returns>The VkResult, or out of date when no swapchain could be made.</returns>
    /// <remarks>Internal so the tests can reach Renew without a surface going out of date.</remarks>
    internal static int Renew(VulkanSwapchain swapchain)
    {
        swapchain.Rebuild();
        return AcquireWhenBuilt(swapchain.Swapchain, swapchain, static built => built.AcquireImage());
    }

    /// <summary>Checks a condition, and only when it holds, a second one that would be invalid to check otherwise.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="first">The first condition.</param>
    /// <param name="state">What the second check needs.</param>
    /// <param name="second">The second check.</param>
    /// <returns>Whether both hold.</returns>
    /// <remarks>Internal so the tests can reach Both without a driver that fails.</remarks>
    internal static bool Both<TState>(bool first, TState state, Func<TState, bool> second) => first && second(state);

    /// <summary>Determines whether a capabilities query succeeded and the surface's images can be copied into.</summary>
    /// <param name="queried">The VkResult of the query.</param>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR it filled.</param>
    /// <returns>Whether they can.</returns>
    /// <remarks>Internal so the tests can reach TakesCopies without a driver that fails.</remarks>
    internal static bool TakesCopies(int queried, ReadOnlySpan<byte> capabilities) => queried == VkConstants.Success && VulkanSwapchain.SupportsTransferDestination(capabilities);

    /// <summary>Determines whether a swapchain got images and every image got its semaphore.</summary>
    /// <param name="count">The number of images.</param>
    /// <param name="semaphores">The semaphores, zero where one could not be made.</param>
    /// <returns>Whether all were made.</returns>
    /// <remarks>Internal so the tests can reach AllMade without a driver that fails.</remarks>
    internal static bool AllMade(uint count, ReadOnlySpan<ulong> semaphores) => count != 0 && !semaphores[..(int)count].Contains(0UL);

    /// <summary>Tries a call once more when the swapchain is out of date.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="result">The VkResult of the first try.</param>
    /// <param name="state">What the retry needs.</param>
    /// <param name="retry">Makes the swapchain again and calls once more.</param>
    /// <returns>The result of the last try.</returns>
    /// <remarks>Internal so the tests can reach RetryWhenStale without a surface going out of date.</remarks>
    internal static int RetryWhenStale<TState>(int result, TState state, Func<TState, int> retry) => result == VkEnums.OutOfDate ? retry(state) : result;

    /// <summary>Calls on a swapchain only when one was made.</summary>
    /// <typeparam name="TState">The type of the state.</typeparam>
    /// <param name="swapchain">The swapchain, or zero.</param>
    /// <param name="state">What the call needs.</param>
    /// <param name="call">The call.</param>
    /// <returns>The call's result, or out of date when there is no swapchain.</returns>
    /// <remarks>Internal so the tests can reach AcquireWhenBuilt without a driver that fails.</remarks>
    internal static int AcquireWhenBuilt<TState>(ulong swapchain, TState state, Func<TState, int> call) => swapchain != 0 ? call(state) : VkEnums.OutOfDate;

    /// <summary>Makes a surface for a Windows window.</summary>
    /// <param name="context">The Vulkan context, made for a window.</param>
    /// <param name="instance">The module handle of the program that owns the window.</param>
    /// <param name="window">The window handle.</param>
    /// <returns>The surface, or 0 when the driver refused.</returns>
    /// <exception cref="EntryPointNotFoundException">The Vulkan loader is not the Windows one.</exception>
    /// <remarks>
    /// Only the Windows Vulkan loader has <c>vkCreateWin32Surface</c>, and the Windows CI runners have no Vulkan driver, so no test
    /// machine can run this. It holds only the native call: <see cref="VulkanSwapchain.WriteWindowSurfaceInfo"/> writes its create info and <see cref="VulkanSwapchain.FromSurface"/>
    /// does the rest, and both are tested.
    /// </remarks>
    [ExcludeFromCodeCoverage]
    internal static ulong CreateWin32Surface(VulkanContext context, nint instance, nint window)
    {
        Span<byte> info = stackalloc byte[VulkanSwapchain.StructSize];
        VulkanSwapchain.WriteWindowSurfaceInfo(info, VkEnums.Win32SurfaceCreateInfoType, instance, window);
        return VkResults.MadeOrNone(NativeMethods.CreateWin32Surface(context.Instance, info, out var surface), surface);
    }

    /// <summary>Tells whether frames can be copied into the images of a surface: they can be the destination of a copy and of a blit in the format that will be chosen.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface.</param>
    /// <returns><see langword="true"/> when they can.</returns>
    internal static bool CanBlitTo(VulkanContext context, ulong surface)
    {
        Span<byte> capabilities = stackalloc byte[VulkanSwapchain.CapabilitiesSize];
        var queried = NativeMethods.GetSurfaceCapabilities(context.PhysicalDevice, surface, capabilities);
        return Both(TakesCopies(queried, capabilities), new SurfaceQuery(context, surface), static query => FormatTakesBlits(query.Context, query.Surface));
    }

    /// <summary>Keeps a side between the smallest and largest a surface allows, letting the largest win when a driver reports them the wrong way round.</summary>
    /// <param name="side">The side the window asked for.</param>
    /// <param name="smallest">The smallest side the surface allows.</param>
    /// <param name="largest">The largest side the surface allows.</param>
    /// <returns>The side to use.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint Fit(uint side, uint smallest, uint largest) => Math.Min(Math.Max(side, smallest), largest);

    /// <summary>Reads a width and height from the capabilities.</summary>
    /// <param name="capabilities">The VkSurfaceCapabilitiesKHR.</param>
    /// <param name="offset">The offset of the width, which the height follows.</param>
    /// <returns>The extent.</returns>
    internal static SurfaceExtent ReadExtent(ReadOnlySpan<byte> capabilities, int offset) =>
        new(MemoryMarshal.Read<uint>(capabilities[offset..]), MemoryMarshal.Read<uint>(capabilities[(offset + ExtentSideSize)..]));

    /// <summary>Determines whether the format chosen for a surface can be blitted into.</summary>
    /// <param name="context">The Vulkan context.</param>
    /// <param name="surface">The surface.</param>
    /// <returns>Whether it can.</returns>
    private static bool FormatTakesBlits(VulkanContext context, ulong surface)
    {
        Span<byte> properties = stackalloc byte[FormatPropertiesSize];
        NativeMethods.GetPhysicalDeviceFormatProperties(context.PhysicalDevice, VulkanSwapchain.ChooseSurfaceFormat(context, surface).Format, properties);
        return VulkanSwapchain.SupportsBlitDestination(properties);
    }
}
