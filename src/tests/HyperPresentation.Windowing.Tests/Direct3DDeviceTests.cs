// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Drives the Direct3D 11 device directly, to reach the sizes and states a backend never asks of it. These run only on Windows.</summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class Direct3DDeviceTests
{
    /// <summary>Why a test is skipped off Windows.</summary>
    private const string WindowsOnly = "Direct3D only runs on Windows.";

    /// <summary>Why a test is skipped when the session has no desktop.</summary>
    private const string NeedsADesktop = "This session has no desktop for a swap chain to present to.";

    /// <summary>The side of the frames in pixels.</summary>
    private const int Side = 8;

    /// <summary>A wider side, for resizing.</summary>
    private const int WiderSide = 16;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>A driver type Direct3D does not have, so making a device for it fails.</summary>
    private const uint UnknownDriver = 99;

    /// <summary>
    /// Verifies that a device without a window refuses to be read before it has a frame, ignores sizes with nothing to draw, reads a
    /// frame once sized, and makes no device for a driver type Direct3D does not have.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceWithoutAWindow_ReadsOnlyOnceSized()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var device = new Direct3DDevice(0);
        var pixels = new byte[Side * Side * BytesPerPixel];
        var unreadable = Throws(() => device.ReadPixels(pixels));
        device.Resize(0, Side);
        device.Resize(Side, 0);
        device.Resize(-1, -1);
        device.Resize(Side, Side);
        device.Present();
        device.ReadPixels(pixels);
        var unknownDriver = device.TryCreate(0, UnknownDriver);

        await Assert.That(unreadable).IsTrue();
        await Assert.That(unknownDriver).IsFalse();
        await Assert.That(device.HasWindow).IsFalse();
        await Assert.That(device.Width).IsEqualTo(Side);
    }

    /// <summary>Verifies that a device for a window presents to it, resizes it and refuses to be read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceForAWindow_PresentsAndRefusesToBeRead()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var device = new Direct3DDevice((nint)window.WindowHandle);
        device.Resize(Side, Side);
        device.Resize(WiderSide, Side);
        device.Present();
        var unreadable = Throws(() => device.ReadPixels(new byte[Side * Side * BytesPerPixel]));

        await Assert.That(device.HasWindow).IsTrue();
        await Assert.That(unreadable).IsTrue();
    }

    /// <summary>Verifies that a failed HRESULT becomes an exception and a successful one does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedHResult_IsAnException()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        HResult.Check(0, "do nothing");

        await Assert.That(static () => HResult.Check(-1, "do something")).Throws<InvalidOperationException>();
    }

    /// <summary>Runs an action and says whether it threw the exception a refused read gives.</summary>
    /// <param name="action">The action.</param>
    /// <returns><see langword="true"/> when it threw <see cref="InvalidOperationException"/>.</returns>
    private static bool Throws(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }
}
