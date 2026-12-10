// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// Checks that a window whose screen could not be read is left as it is. Real full screen windows are covered by
/// Win32WindowLifecycleTests; this case touches no window, so it runs on every operating system.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class Win32FullScreenTests
{
    /// <summary>Verifies that when Windows could not read the screen's size the window is not changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FillScreen_ScreenNotRead_LeavesTheWindow()
    {
        bool filled;
        unsafe
        {
            filled = Win32FullScreen.FillScreen(0, 0, 0, null);
        }

        await Assert.That(filled).IsFalse();
    }
}
