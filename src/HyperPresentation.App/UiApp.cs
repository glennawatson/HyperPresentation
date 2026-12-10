// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Platform.Linux;
using HyperPresentation.Platform.MacOS;
using HyperPresentation.Platform.Windows;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;

namespace HyperPresentation.App;

/// <summary>
/// Opens a native window on the platform the app runs on and runs a tree of elements in it: Wayland or X11 on Linux, Win32 on
/// Windows, Cocoa on macOS, drawn on the GPU with the CPU as the fallback, and published to the platform's screen readers.
/// </summary>
public static class UiApp
{
    /// <summary>Opens a window for a tree of elements, drawn on the GPU when one starts.</summary>
    /// <param name="applicationId">The app's id: on Linux, the name of its .desktop file without the extension.</param>
    /// <param name="content">The tree; for a JSON layout, the generated view's <c>Content</c>.</param>
    /// <param name="options">How the window opens and looks.</param>
    /// <returns>The running window; call <see cref="UiWindow.Run"/>, and dispose it to close the window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static UiWindow Open(string applicationId, IElement content, UiWindowOptions options) =>
        Open(applicationId, content, options, RenderBackendPreference.Gpu);

    /// <summary>Opens a window for a tree of elements.</summary>
    /// <param name="applicationId">The app's id: on Linux, the name of its .desktop file without the extension.</param>
    /// <param name="content">The tree; for a JSON layout, the generated view's <c>Content</c>.</param>
    /// <param name="options">How the window opens and looks.</param>
    /// <param name="preference">Which render backend to try first; the CPU is always the fallback.</param>
    /// <returns>The running window; call <see cref="UiWindow.Run"/>, and dispose it to close the window.</returns>
    public static UiWindow Open(string applicationId, IElement content, UiWindowOptions options, RenderBackendPreference preference)
    {
        ArgumentException.ThrowIfNullOrEmpty(applicationId);
        ArgumentNullException.ThrowIfNull(options);
        return Attach(OpenPlatform(Choose(OperatingSystem.IsWindows(), OperatingSystem.IsMacOS()), applicationId, preference, options.Logger), content, options);
    }

    /// <summary>Opens a window for a tree of elements and reads its events until the user closes it.</summary>
    /// <param name="applicationId">The app's id: on Linux, the name of its .desktop file without the extension.</param>
    /// <param name="content">The tree; for a JSON layout, the generated view's <c>Content</c>.</param>
    /// <param name="options">How the window opens and looks.</param>
    [ExcludeFromCodeCoverage]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Run(string applicationId, IElement content, UiWindowOptions options) =>
        // Excluded because it opens a real window and reads its events until a person closes it, which no test can do and then
        // return. Opening is tested through Open, and the reading and closing through RunUntilClosed.
        RunUntilClosed(Open(applicationId, content, options));

    /// <summary>Runs a tree of elements in a platform window, closing the window when the tree is refused.</summary>
    /// <param name="opened">The platform window and its screen reader bridge, which this now owns.</param>
    /// <param name="content">The tree.</param>
    /// <param name="options">How the window opens and looks.</param>
    /// <returns>The running window.</returns>
    internal static UiWindow Attach(AccessibleWindow opened, IElement content, UiWindowOptions options)
    {
        try
        {
            return UiWindow.Attach(opened.Window, content, options, opened);
        }
        catch
        {
            opened.Dispose();
            throw;
        }
    }

    /// <summary>Reads a window's events until it closes, then disposes it.</summary>
    /// <param name="window">The window, which this now owns.</param>
    internal static void RunUntilClosed(UiWindow window)
    {
        using (window)
        {
            window.Run();
        }
    }

    /// <summary>Finds which platform's windows to open.</summary>
    /// <param name="isWindows">Whether the app runs on Windows.</param>
    /// <param name="isMacOS">Whether the app runs on macOS.</param>
    /// <returns>The platform; any other system opens Linux windows through Wayland or X11.</returns>
    internal static NativePlatform Choose(bool isWindows, bool isMacOS) => (isWindows, isMacOS) switch
    {
        (true, _) => NativePlatform.Windows,
        (_, true) => NativePlatform.MacOS,
        _ => NativePlatform.Linux,
    };

    /// <summary>Opens a platform's window.</summary>
    /// <param name="platform">The platform the app runs on.</param>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="preference">Which render backend to try first.</param>
    /// <param name="logger">The logger accessibility problems are reported to.</param>
    /// <returns>The window and its screen reader bridge.</returns>
    [ExcludeFromCodeCoverage]
    private static AccessibleWindow OpenPlatform(NativePlatform platform, string applicationId, RenderBackendPreference preference, ILogger logger) =>
        // Excluded because each arm calls one operating system's native window API, which exists only on that system and opens a
        // real window there. The choice of arm is tested through Choose, and what is done with the window through Attach.
        platform switch
    {
        NativePlatform.Windows when OperatingSystem.IsWindows() => WindowsPlatform.Open(preference, logger),
        NativePlatform.MacOS when OperatingSystem.IsMacOS() => MacOSPlatform.Open(preference),
        _ => LinuxPlatform.Open(applicationId, preference, logger),
    };
}
