// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Rendering.Vulkan;

namespace HyperPresentation.Platform.Linux.X11;

/// <summary>
/// The part of an X11 window that attaches the Vulkan backend. It runs only where a GPU driver can present to a window, so it is
/// tested on a machine with a GPU and left out of CI coverage, whose Linux runner has no driver.
/// </summary>
public sealed partial class X11Window
{
    /// <summary>Lets go of the GPU context the window was given but never used.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ReleaseGpu() => Interlocked.Exchange(ref _gpu, null)?.Dispose();

    /// <summary>Starts the Vulkan backend and attaches it to this window.</summary>
    /// <returns>The backend, or <see langword="null"/> when the machine has no GPU that can present to an X11 window.</returns>
    private VulkanRenderBackend? StartVulkan()
    {
        // Xlib hands back the display pointer of the default screen, which is the pointer Vulkan needs. The surface keeps it after the
        // call, and the window disposes the backend before it closes the display, so the pointer outlives the surface.
        return (Interlocked.Exchange(ref _gpu, null) ?? VulkanContext.TryCreate(VulkanSurfaceKind.Xlib)) is not { } context
            ? null
            : Disposal.KeepIf(
                new VulkanRenderBackend(context),
                this,
                static (backend, window) => backend.TryPresentToXlibWindow(
                    NativeMethods.XDisplayOfScreen(NativeMethods.XDefaultScreenOfDisplay(window.Display)),
                    (nuint)window._session.Ids.Window));
    }
}
