// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Platform.Linux.Wayland;
using HyperPresentation.Platform.Linux.X11;
using HyperPresentation.Windowing.Accessibility;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Platform.Linux;

/// <summary>
/// Opens the window of a Linux session. A Wayland session, one with <c>WAYLAND_DISPLAY</c> or <c>WAYLAND_SOCKET</c> set, gets Wayland and
/// nothing else; X11 is used only without one, or when it is asked for by name.
/// </summary>
public static class LinuxWindows
{
    /// <summary>The environment variable that forces a window system: <c>wayland</c> or <c>x11</c>.</summary>
    public static readonly string WindowSystemVariable = "HYPERPRESENTATION_WINDOW_SYSTEM";

    /// <summary>Opens a window on the session's window system.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes the window to AT-SPI.</param>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>.</param>
    /// <param name="system">Receives the window system that was used.</param>
    /// <returns>The window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IPlatformWindow Open(RenderBackendPreference preference, IAccessibilityBridge accessibility, string applicationId, out LinuxWindowSystem system) =>
        Open(preference, accessibility, applicationId, NullLogger.Instance, out system);

    /// <summary>Opens a window as <see cref="Open(RenderBackendPreference, IAccessibilityBridge, string, out LinuxWindowSystem)"/> does, reporting the errors an X server sends to a logger.</summary>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes the window to AT-SPI.</param>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>.</param>
    /// <param name="logger">Where the errors an X server reports for the window's requests go.</param>
    /// <param name="system">Receives the window system that was used.</param>
    /// <returns>The window.</returns>
    public static IPlatformWindow Open(RenderBackendPreference preference, IAccessibilityBridge accessibility, string applicationId, ILogger logger, out LinuxWindowSystem system)
    {
        system = ChooseSystem();
        return OpenOn(system, preference, accessibility, applicationId, logger);
    }

    /// <summary>Opens a window on a window system asked for by name, whatever the session is.</summary>
    /// <param name="system">The window system.</param>
    /// <param name="preference">What the settings ask for.</param>
    /// <param name="accessibility">The bridge that publishes the window to AT-SPI.</param>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>.</param>
    /// <param name="logger">Where the errors an X server reports for the window's requests go.</param>
    /// <returns>The window.</returns>
    /// <exception cref="PlatformNotSupportedException">The window system could not start.</exception>
    public static IPlatformWindow OpenOn(LinuxWindowSystem system, RenderBackendPreference preference, IAccessibilityBridge accessibility, string applicationId, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(accessibility);
        ArgumentNullException.ThrowIfNull(logger);
        if (system == LinuxWindowSystem.X11)
        {
            return new X11Window(preference, accessibility, X11Vulkan.ContextFor(preference, HasX11Display()), null, logger, X11Patience.Standard, applicationId);
        }

        // It draws with the GPU when the compositor takes dmabufs and the GPU can share them, and with the CPU otherwise.
        try
        {
            return new WaylandWindow(preference, accessibility, applicationId);
        }
        catch (Exception error) when (IsReasonToTryX11(error))
        {
            throw new PlatformNotSupportedException($"The Wayland window could not start: {error.Message} Set {WindowSystemVariable}=x11 to use X11 instead.", error);
        }
    }

    /// <summary>Gets the window system a window opens on: the one forced by <see cref="WindowSystemVariable"/>, or the session's.</summary>
    /// <returns>The window system.</returns>
    /// <exception cref="PlatformNotSupportedException">The variable names no window system.</exception>
    public static LinuxWindowSystem ChooseSystem()
    {
        var forced = Environment.GetEnvironmentVariable(WindowSystemVariable);
        if (!string.IsNullOrEmpty(forced))
        {
            return Enum.TryParse<LinuxWindowSystem>(forced, true, out var system) && Enum.IsDefined(system)
                ? system
                : throw new PlatformNotSupportedException($"{WindowSystemVariable} is '{forced}'; it takes wayland or x11.");
        }

        return IsSet("WAYLAND_DISPLAY") || IsSet("WAYLAND_SOCKET") || WaylandConnection.HasTakenSocket() ? LinuxWindowSystem.Wayland : LinuxWindowSystem.X11;
    }

    /// <summary>Tells whether an error means the Wayland session cannot host a window, so that only X11, asked for by name, would.</summary>
    /// <param name="error">Why the window could not open.</param>
    /// <returns><see langword="true"/> for a compositor without xdg-shell or wl_shm, or one that stops answering.</returns>
    public static bool IsReasonToTryX11(Exception error) => error is PlatformNotSupportedException or TimeoutException or IOException;

    /// <summary>Tells whether the session names an X server.</summary>
    /// <returns><see langword="true"/> when DISPLAY is set.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool HasX11Display() => IsSet("DISPLAY");

    /// <summary>Tells whether an environment variable holds something.</summary>
    /// <param name="variable">The variable.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool IsSet(string variable) => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(variable));
}
