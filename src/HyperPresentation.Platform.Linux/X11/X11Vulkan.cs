// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>Finds the GPU an X11 window draws with. It needs a GPU driver that can present to a window, so it is tested on a machine with a GPU.</summary>
internal static class X11Vulkan
{
    /// <summary>Makes the GPU context an X11 window draws with.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="hasDisplay">Whether the session names an X server.</param>
    /// <returns>The context, or <see langword="null"/> when the settings ask for the CPU, there is no X server, or no GPU can present to a window.</returns>
    internal static VulkanContext? ContextFor(RenderBackendPreference preference, bool hasDisplay) =>
        preference == RenderBackendPreference.Cpu || !hasDisplay
            ? null
            : Disposal.KeepIf(VulkanContext.TryCreate(VulkanSurfaceKind.Xlib), static made => made.CanPresent);

    /// <summary>Starts the Vulkan backend and attaches it to a window.</summary>
    /// <param name="display">The open Xlib display.</param>
    /// <param name="window">The X11 window's id.</param>
    /// <param name="given">A context already made for the window, which this now owns, or <see langword="null"/> to make one.</param>
    /// <returns>The backend, or <see langword="null"/> when the machine has no GPU that can present to an X11 window.</returns>
    internal static VulkanRenderBackend? Start(nint display, nuint window, VulkanContext? given)
    {
        if ((given ?? VulkanContext.TryCreate(VulkanSurfaceKind.Xlib)) is not { } context)
        {
            return null;
        }

        // Xlib hands back the display pointer of the default screen, which is the pointer Vulkan needs. The surface keeps it after the
        // call, and the window disposes the backend before it closes the display, so the pointer outlives the surface.
        var backend = new VulkanRenderBackend(context);
        if (backend.TryPresentToXlibWindow(NativeMethods.XDisplayOfScreen(NativeMethods.XDefaultScreenOfDisplay(display)), window))
        {
            return backend;
        }

        backend.Dispose();
        return null;
    }
}
