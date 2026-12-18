// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D12;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Drives the Direct3D 12 device directly, to reach the sizes and states a backend never asks of it. These run only on Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3D12DeviceTests
{
    /// <summary>Why a test is skipped when the session has no desktop.</summary>
    private const string NeedsADesktop = "This session has no desktop for a swap chain to present to.";

    /// <summary>The side of the frames in pixels.</summary>
    private const int Side = 8;

    /// <summary>A wider side, for resizing.</summary>
    private const int WiderSide = 16;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>Verifies that a device without a window refuses to be read before it has a frame, ignores sizes with nothing to draw, and is not removed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceWithoutAWindow_ReadsOnlyOnceSized()
    {
        using var device = new Direct3D12Device(0);
        var pixels = new byte[Side * Side * BytesPerPixel];
        var unreadable = Throws(() => device.ReadPixels(pixels));
        device.Resize(0, Side);
        device.Resize(Side, 0);
        device.Resize(-1, -1);
        var hadTarget = device.HasTarget;
        device.Resize(Side, Side);

        await Assert.That(unreadable).IsTrue();
        await Assert.That(hadTarget).IsFalse();
        await Assert.That(device.HasTarget).IsTrue();
        await Assert.That(device.HasWindow).IsFalse();
    }

    /// <summary>Verifies that a device for a window presents to it, resizes it and refuses to be read back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceForAWindow_PresentsAndRefusesToBeRead()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var device = new Direct3D12Device((nint)window.WindowHandle);
        device.Resize(Side, Side);
        device.BeginFrame();
        device.EndFrame();
        device.Resize(WiderSide, Side);
        var unreadable = Throws(() => device.ReadPixels(new byte[Side * Side * BytesPerPixel]));

        await Assert.That(device.HasWindow).IsTrue();
        await Assert.That(unreadable).IsTrue();
    }

    /// <summary>Verifies that a device is refused for a window that was destroyed after its handle was kept, and for a handle no window ever had, on every host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceForAWindowThatIsGone_IsRefused()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        nint destroyed;
        using (var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge()))
        {
            destroyed = (nint)window.WindowHandle;
        }

        using (Assert.Multiple())
        {
            await Assert.That(Throws(() => new Direct3D12Device(destroyed).Dispose())).IsTrue();
            await Assert.That(Throws(static () => new Direct3D12Device(0xDEAD).Dispose())).IsTrue();
        }
    }

    /// <summary>
    /// Verifies that a fence event Windows would not make and a wait that ended without the GPU are refused, and that a wait given up
    /// while disposing reports it. These touch no GPU, so they run on every operating system.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FenceFailures_AreRefusedOrGivenUp()
    {
        const nint madeEvent = 0x40;
        const uint timedOut = 0x102;

        using (Assert.Multiple())
        {
            await Assert.That(Direct3D12Device.FenceEvent(madeEvent)).IsEqualTo(madeEvent);
            await Assert.That(static () => Direct3D12Device.FenceEvent(0)).Throws<InvalidOperationException>();
            await Assert.That(static () => Direct3D12Device.Waited(0)).ThrowsNothing();
            await Assert.That(static () => Direct3D12Device.Waited(timedOut)).Throws<InvalidOperationException>();
            await Assert.That(Direct3D12Device.WaitOrGiveUp(0, static _ => { })).IsTrue();
            await Assert.That(Direct3D12Device.WaitOrGiveUp(0, static _ => throw new InvalidOperationException("The GPU hung."))).IsFalse();
        }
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
