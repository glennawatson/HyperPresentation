// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Opens a window through the platform entry point. It runs only on Windows.</summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class WindowsPlatformTests
{
    /// <summary>Verifies that the entry point gives a Win32 window with a UI Automation bridge.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_GivesAWin32WindowWithUiAutomation()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Win32 windows only run on Windows.");
            return;
        }

        using var opened = WindowsPlatform.Open(RenderBackendPreference.Cpu);

        await Assert.That(opened.Window).IsTypeOf<Win32Window>();
        await Assert.That(opened.Accessibility).IsTypeOf<UiaAccessibilityBridge>();
    }
}
