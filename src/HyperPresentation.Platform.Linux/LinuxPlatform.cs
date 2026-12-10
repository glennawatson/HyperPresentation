// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Platform.Linux;

/// <summary>Opens an app's window on Linux, published to screen readers through AT-SPI.</summary>
public static class LinuxPlatform
{
    /// <summary>Opens a window on the best window system the session offers, drawn by the render backend the app chose unless the environment overrides it.</summary>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>, which compositors use to find its icon.</param>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow Open(string applicationId, RenderBackendPreference preference) =>
        Open(applicationId, preference, NullLogger.Instance);

    /// <summary>Opens a window as <see cref="Open(string, RenderBackendPreference)"/> does, reporting accessibility problems to a logger.</summary>
    /// <param name="applicationId">The application id, the name of the app's desktop file without <c>.desktop</c>.</param>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <param name="logger">The logger accessibility problems are reported to.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    public static AccessibleWindow Open(string applicationId, RenderBackendPreference preference, ILogger logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        var accessibility = new AtSpiAccessibilityBridge(logger);
        try
        {
            return new(LinuxWindows.Open(RenderBackendChoices.Choose(preference), accessibility, applicationId, out _), accessibility);
        }
        catch
        {
            accessibility.Dispose();
            throw;
        }
    }
}
