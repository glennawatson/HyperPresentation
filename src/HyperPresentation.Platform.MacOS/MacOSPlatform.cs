// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Platform.MacOS.Cocoa;
using HyperPresentation.Windowing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Platform.MacOS;

/// <summary>
/// Opens an app's window on macOS, published to screen readers through NSAccessibility. On <c>net10.0-macos</c> the app calls
/// <c>NSApplication.Init()</c> on its main thread first, as the .NET 10 macOS template does, because those bindings refuse AppKit
/// calls until it has run. The .NET 11 bindings need no such call.
/// </summary>
[SupportedOSPlatform("macos15.0")]
public static class MacOSPlatform
{
    /// <summary>Opens a Cocoa window on the main thread, drawn by the render backend the app chose unless the environment overrides it.</summary>
    /// <param name="preference">The render backend the app's settings ask for.</param>
    /// <returns>The window and its accessibility bridge, owned by the caller.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AccessibleWindow Open(RenderBackendPreference preference) =>
        DisposeOnFailure.Make(
            new MacAccessibilityBridge(),
            RenderBackendChoices.Choose(preference),
            static (accessibility, chosen) => new AccessibleWindow(new CocoaWindow(chosen, accessibility), accessibility));
}
