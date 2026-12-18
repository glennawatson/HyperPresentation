// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Linux;

/// <summary>
/// The part of the window choice that looks for a GPU. It finds one only where a GPU driver can present to a window, so it is tested
/// on a machine with a GPU and left out of CI coverage, whose Linux runner has no driver.
/// </summary>
public static partial class LinuxWindows
{
    /// <summary>Makes the GPU context an X11 window draws with.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <returns>The context, or <see langword="null"/> when the settings ask for the CPU, there is no X server, or no GPU can present to a window.</returns>
    private static VulkanContext? X11Gpu(RenderBackendPreference preference) =>
        preference == RenderBackendPreference.Cpu || !HasX11Display()
            ? null
            : Disposal.KeepIf(VulkanContext.TryCreate(VulkanSurfaceKind.Xlib), static made => made.CanPresent);
}
