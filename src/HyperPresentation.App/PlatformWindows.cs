// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.Windows;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.App;

/// <summary>Opens the windows of the platforms the plain .NET targets support: Wayland or X11 on Linux, and Win32 on Windows.</summary>
internal static class PlatformWindows
{
    /// <summary>Opens a platform's window.</summary>
    /// <param name="platform">The platform the app runs on.</param>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="preference">Which render backend to try first.</param>
    /// <param name="logger">The logger accessibility problems are reported to.</param>
    /// <returns>The window and its screen reader bridge.</returns>
    /// <exception cref="PlatformNotSupportedException">The app runs on macOS, whose windows need a macOS target.</exception>
    internal static AccessibleWindow Open(NativePlatform platform, string applicationId, RenderBackendPreference preference, ILogger logger)
    {
        // AppKit is reached through the macOS bindings, which only an app built for net10.0-macos or net11.0-macos carries.
        if (platform == NativePlatform.MacOS)
        {
            throw new PlatformNotSupportedException("A macOS app must target net10.0-macos or net11.0-macos to open windows.");
        }

        return OpenNative(platform, applicationId, preference, logger);
    }

    /// <summary>Opens a Windows or Linux window.</summary>
    /// <param name="platform">The platform the app runs on.</param>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="preference">Which render backend to try first.</param>
    /// <param name="logger">The logger accessibility problems are reported to.</param>
    /// <returns>The window and its screen reader bridge.</returns>
    [ExcludeFromCodeCoverage]
    private static AccessibleWindow OpenNative(NativePlatform platform, string applicationId, RenderBackendPreference preference, ILogger logger) =>
        // Excluded because each arm calls one operating system's native window API, which exists only on that system and opens a
        // real window there. The choice of arm is tested through UiApp.Choose, and what is done with the window through UiApp.Attach.
        platform == NativePlatform.Windows && OperatingSystem.IsWindows()
            ? WindowsPlatform.Open(preference, logger)
            : LinuxPlatform.Open(applicationId, preference, logger);
}
