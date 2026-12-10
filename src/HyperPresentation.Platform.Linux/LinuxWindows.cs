// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Rendering.Vulkan;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Linux;

/// <summary>Opens the window of a Linux session: Wayland when a compositor is reachable, otherwise X11.</summary>
public static class LinuxWindows
{
    /// <summary>Opens a window on the best window system the session offers.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes the window to AT-SPI.</param>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>.</param>
    /// <param name="system">Receives the window system that was used.</param>
    /// <returns>The window.</returns>
    public static IPlatformWindow Open(RenderBackendPreference preference, IAccessibilityBridge accessibility, string applicationId, out LinuxWindowSystem system)
    {
        ArgumentNullException.ThrowIfNull(accessibility);

        // A Wayland session gets a Wayland window. It draws with the GPU when the compositor takes dmabufs and the GPU can share them,
        // and with the CPU otherwise.
        if (WaylandWindow.IsAvailable() && TryOpenWayland(preference, accessibility, applicationId) is { } wayland)
        {
            system = LinuxWindowSystem.Wayland;
            return wayland;
        }

        system = LinuxWindowSystem.X11;
        return preference == RenderBackendPreference.Cpu
            || !HasX11Display()
            || Disposal.KeepIf(VulkanContext.TryCreate(forWindow: true), static made => made.CanPresent) is not { } context
            ? new X11Window(preference, accessibility)
            : new X11Window(preference, accessibility, context);
    }

    /// <summary>Tells whether a Wayland window that could not open is a reason to try X11 rather than a failure.</summary>
    /// <param name="error">Why the window could not open.</param>
    /// <returns><see langword="true"/> for a compositor without xdg-shell or wl_shm, or one that stops answering.</returns>
    internal static bool IsReasonToTryX11(Exception error) => error is PlatformNotSupportedException or TimeoutException or IOException;

    /// <summary>Tells whether the session names an X server.</summary>
    /// <returns><see langword="true"/> when DISPLAY is set.</returns>
    private static bool HasX11Display() => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"));

    /// <summary>Opens a Wayland window, or reports that the compositor cannot host one.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The accessibility bridge.</param>
    /// <param name="applicationId">The application id.</param>
    /// <returns>The window, or <see langword="null"/> when the compositor lacks a protocol the platform layer needs or does not answer.</returns>
    private static WaylandWindow? TryOpenWayland(RenderBackendPreference preference, IAccessibilityBridge accessibility, string applicationId)
    {
        try
        {
            return new(preference, accessibility, applicationId);
        }
        catch (Exception ex) when (IsReasonToTryX11(ex))
        {
            // A compositor without xdg-shell or wl_shm, or one that stops answering, is a reason to try X11 (through XWayland), not a failure.
            return null;
        }
    }
}
