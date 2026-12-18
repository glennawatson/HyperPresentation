// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Asks whether a window handle names a window: no for 0 and for handles no window has, yes for a window that is open, and no again once it is destroyed.</summary>
public sealed class Win32WindowHandleTests
{
    /// <summary>Why a test is skipped when the session has no desktop.</summary>
    private const string NeedsADesktop = "This session has no desktop to open a window on.";

    /// <summary>Verifies that 0 names no window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Exists_ZeroNamesNoWindow() => await Assert.That(Win32WindowHandle.Exists(0)).IsFalse();

    /// <summary>Verifies that a handle with its top bit set, which no window has, is refused without throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Exists_AnyHandleNoWindowHas_IsRefused()
    {
        var checkedCases = 0;
        Gen.Int[1, int.MaxValue].Sample(
            number =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return !Win32WindowHandle.Exists(-(nint)number);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that an open window exists and a destroyed one does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Exists_OpenWindow_YesThenNoOnceDestroyed()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        nint handle;
        bool whileOpen;
        using (var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge()))
        {
            handle = (nint)window.WindowHandle;
            whileOpen = Win32WindowHandle.Exists(handle);
        }

        using (Assert.Multiple())
        {
            await Assert.That(whileOpen).IsTrue();
            await Assert.That(Win32WindowHandle.Exists(handle)).IsFalse();
        }
    }
}
