// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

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
        var opened = OpenPlatform(applicationId, preference, options.Logger);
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

    /// <summary>Opens a window for a tree of elements and reads its events until the user closes it.</summary>
    /// <param name="applicationId">The app's id: on Linux, the name of its .desktop file without the extension.</param>
    /// <param name="content">The tree; for a JSON layout, the generated view's <c>Content</c>.</param>
    /// <param name="options">How the window opens and looks.</param>
    public static void Run(string applicationId, IElement content, UiWindowOptions options)
    {
        using var window = Open(applicationId, content, options);
        window.Run();
    }

    /// <summary>Opens the platform's window.</summary>
    /// <param name="applicationId">The app's id.</param>
    /// <param name="preference">Which render backend to try first.</param>
    /// <param name="logger">The logger accessibility problems are reported to.</param>
    /// <returns>The window and its screen reader bridge.</returns>
    private static AccessibleWindow OpenPlatform(string applicationId, RenderBackendPreference preference, ILogger logger)
    {
        if (OperatingSystem.IsWindows())
        {
            return WindowsPlatform.Open(preference, logger);
        }

        return OperatingSystem.IsMacOS() ? MacOSPlatform.Open(preference) : LinuxPlatform.Open(applicationId, preference, logger);
    }
}
