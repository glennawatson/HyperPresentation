// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.Platform.Windows;

/// <summary>Opens an app's window on Windows, published to screen readers through UI Automation.</summary>
[SupportedOSPlatform("windows")]
public static class WindowsPlatform
{
    /// <summary>Opens a Win32 window drawn by the render backend the app chose unless the environment overrides it.</summary>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow Open(RenderBackendPreference preference) => Open(preference, NullLogger.Instance);

    /// <summary>Opens a window as <see cref="Open(RenderBackendPreference)"/> does, reporting accessibility problems to a logger.</summary>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <param name="logger">The logger accessibility problems are reported to.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow Open(RenderBackendPreference preference, ILogger logger) =>
        DisposeOnFailure.Make(
            new UiaAccessibilityBridge(logger),
            RenderBackendChoices.Choose(preference),
            static (accessibility, chosen) => new AccessibleWindow(new Win32Window(chosen, accessibility), accessibility));
}
