// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.Windows;

/// <summary>Opens an app's window on Windows, published to screen readers through UI Automation.</summary>
[SupportedOSPlatform("windows")]
public static class WindowsPlatform
{
    /// <summary>Opens a Win32 window drawn by the render backend the app chose unless the environment overrides it.</summary>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    public static AccessibleWindow Open(RenderBackendPreference preference)
    {
        var accessibility = new UiaAccessibilityBridge();
        try
        {
            return new(new Win32Window(RenderBackendChoices.Choose(preference), accessibility), accessibility);
        }
        catch
        {
            accessibility.Dispose();
            throw;
        }
    }
}
