// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using CsCheck;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Rendering.Direct3D;
using HyperPresentation.Rendering.Direct3D.Interop;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using TestNative = HyperPresentation.Windowing.Tests.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Drives the Direct3D 11 device directly, to reach the sizes and states a backend never asks of it. These run only on Windows.</summary>
[SupportedOSPlatform("windows")]
public sealed class Direct3DDeviceTests
{
    /// <summary>Why a test is skipped when the session has no desktop.</summary>
    private const string NeedsADesktop = "This session has no desktop for a swap chain to present to.";

    /// <summary>The side of the frames in pixels.</summary>
    private const int Side = 8;

    /// <summary>A wider side, for resizing.</summary>
    private const int WiderSide = 16;

    /// <summary>The bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The frames presented in a row, more than the frames a device lets the GPU fall behind.</summary>
    private const int FramesInARow = 64;

    /// <summary>A driver type Direct3D does not have, so making a device for it fails.</summary>
    private const uint UnknownDriver = 99;

    /// <summary>The Direct3D driver type for a hardware adapter (D3D_DRIVER_TYPE_HARDWARE).</summary>
    private const uint Hardware = 1;

    /// <summary>The DXGI result for a device that hung (DXGI_ERROR_DEVICE_HUNG).</summary>
    private const int DeviceHung = unchecked((int)0x887A0006);

    /// <summary>The DXGI result for a device that was removed (DXGI_ERROR_DEVICE_REMOVED).</summary>
    private const int DeviceRemoved = unchecked((int)0x887A0005);

    /// <summary>The DXGI result for a device that was reset (DXGI_ERROR_DEVICE_RESET).</summary>
    private const int DeviceReset = unchecked((int)0x887A0007);

    /// <summary>The DXGI result for a driver that failed inside (DXGI_ERROR_DRIVER_INTERNAL_ERROR).</summary>
    private const int DriverInternalError = unchecked((int)0x887A0020);

    /// <summary>The DXGI result that says the window is hidden but the frame was fine (DXGI_STATUS_OCCLUDED).</summary>
    private const int Occluded = 0x087A0001;

    /// <summary>The DXGI result for a bad call, which leaves the device usable (DXGI_ERROR_INVALID_CALL).</summary>
    private const int InvalidCall = unchecked((int)0x887A0001);

    /// <summary>The setting that allows the Alt+Enter test, because the test could switch the display mode.</summary>
    private const string AltEnterVariable = "HYPERPRESENTATION_ALT_ENTER_TEST";

    /// <summary>The message a window gets for a key pressed with Alt held (WM_SYSKEYDOWN).</summary>
    private const uint SystemKeyDownMessage = 0x0104;

    /// <summary>The virtual key code of Enter (VK_RETURN).</summary>
    private const nuint ReturnKey = 0x0D;

    /// <summary>The key data of Alt+Enter: one repeat, the Enter scan code 0x1C, and the Alt-held bit.</summary>
    private const nint AltEnterKeyData = (0x1C << 16) | 0x20000001;

    /// <summary>How many times the window's messages are pumped after Alt+Enter is posted.</summary>
    private const int PumpRounds = 5;

    /// <summary>How long each pump waits for a message, in milliseconds.</summary>
    private const int PumpMilliseconds = 50;

    /// <summary>Gets a value indicating whether the Alt+Enter test may run: the setting is 1, or a GitHub Actions runner, which is a throwaway machine, is the host.</summary>
    private static bool AltEnterTestAllowed =>
        Environment.GetEnvironmentVariable(AltEnterVariable) == "1" || Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";

    /// <summary>
    /// Verifies that a device without a window refuses to be read before it has a frame, ignores sizes with nothing to draw, reads a
    /// frame once sized, and makes no device for a driver type Direct3D does not have.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceWithoutAWindow_ReadsOnlyOnceSized()
    {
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

    /// <summary>
    /// Verifies that no device is made for a driver type that cannot go with a null adapter: unknown, below hardware, above WARP,
    /// or not a Direct3D value at all. Windows refuses these itself, and a layer such as DXVK would not, so the device checks them.
    /// </summary>
    /// <param name="driver">The driver type.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0U)]
    [Arguments(6U)]
    [Arguments(UnknownDriver)]
    [Arguments(uint.MaxValue)]
    public async Task TryCreate_DriverTypeNoAdapterCanUse_IsRefused(uint driver)
    {
        using var device = new Direct3DDevice(0);

        await Assert.That(device.TryCreate(0, driver)).IsFalse();
    }

    /// <summary>
    /// Verifies that a device without a window can present many frames in a row and still be read back. It waits for the GPU to be
    /// within two frames, so a fast caller cannot queue frames without end, which DXVK answers by running out of memory.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceWithoutAWindow_PresentsManyFramesInARow()
    {
        using var device = new Direct3DDevice(0);
        device.Resize(Side, Side);
        for (var frame = 0; frame < FramesInARow; frame++)
        {
            device.Present();
        }

        var pixels = new byte[Side * Side * BytesPerPixel];
        device.ReadPixels(pixels);

        await Assert.That(pixels.Length).IsEqualTo(Side * Side * BytesPerPixel);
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
        HResult.Check(0, "do nothing");

        await Assert.That(static () => HResult.Check(-1, "do something")).Throws<InvalidOperationException>();
    }

    /// <summary>Verifies that a frame whose present reports a lost device marks the device lost without throwing, so the backend can report it dead.</summary>
    /// <param name="result">The result of the present.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(DeviceHung)]
    [Arguments(DeviceRemoved)]
    [Arguments(DeviceReset)]
    [Arguments(DriverInternalError)]
    public async Task Shown_LostDevice_MarksTheDeviceLost(int result)
    {
        using var device = new Direct3DDevice(0);
        var lostBefore = device.IsLost;

        device.Shown(result);
        device.Shown(result);

        await Assert.That(lostBefore).IsFalse();
        await Assert.That(device.IsLost).IsTrue();
    }

    /// <summary>Verifies that a present that worked, or that only found the window hidden, leaves the device usable, and any other failure is an exception.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Shown_OtherResults_KeepTheDeviceOrThrow()
    {
        using var device = new Direct3DDevice(0);

        device.Shown(0);
        device.Shown(Occluded);
        var refused = Throws(() => device.Shown(InvalidCall));

        await Assert.That(refused).IsTrue();
        await Assert.That(device.IsLost).IsFalse();
    }

    /// <summary>Verifies that any call's result keeps the device, loses it or throws, the same way for both Direct3D versions.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeptDevice_AnyResult_KeepsLosesOrThrows()
    {
        using var eleven = new Direct3DDevice(0);
        using var twelve = new HyperPresentation.Rendering.Direct3D12.Direct3D12Device(0);

        int[] known = [DeviceHung, DeviceRemoved, DeviceReset, DriverInternalError, 0, Occluded, InvalidCall];
        Gen.Select(Gen.Bool, Gen.Int, Gen.Int[0, known.Length - 1], (any, number, index) => any ? number : known[index]).Sample(
            result =>
            {
                var lost = result is DeviceHung or DeviceRemoved or DeviceReset or DriverInternalError;
                return !lost && result < 0
                    ? Throws(() => eleven.KeptDevice(result, "work")) && Throws(() => twelve.KeptDevice(result, "work"))
                    : eleven.KeptDevice(result, "work") != lost && twelve.KeptDevice(result, "work") != lost;
            },
            threads: 1);

        eleven.Resize(1, 1);
        await Assert.That(eleven.KeptDevice(DeviceRemoved, "work")).IsFalse();
        await Assert.That(eleven.IsLost).IsTrue();
        await Assert.That(twelve.KeptDevice(DeviceRemoved, "work")).IsFalse();
        await Assert.That(twelve.IsLost).IsTrue();
    }

    /// <summary>Verifies that a resize or a wait that finds the device removed records it rather than throwing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResizeAndWait_FindingTheDeviceRemoved_RecordIt()
    {
        using var eleven = new Direct3DDevice(0);
        eleven.Resize(Side, Side);
        eleven.BindWindowBuffer(0);
        var keptEleven = !eleven.IsLost;
        eleven.BindWindowBuffer(DeviceRemoved);

        using var resized = new HyperPresentation.Rendering.Direct3D12.Direct3D12Device(0);
        resized.Resize(Side, Side);
        resized.BindWindowBuffers(0);
        resized.WaitForFence(0, 0);
        var keptTwelve = !resized.IsLost;
        resized.BindWindowBuffers(DeviceRemoved);

        using var signalled = new HyperPresentation.Rendering.Direct3D12.Direct3D12Device(0);
        signalled.WaitForFence(DeviceRemoved, 1);

        using var awaited = new HyperPresentation.Rendering.Direct3D12.Direct3D12Device(0);
        awaited.AwaitFenceEvent(DeviceRemoved);

        await Assert.That(keptEleven && keptTwelve).IsTrue();
        await Assert.That(eleven.IsLost && resized.IsLost && signalled.IsLost && awaited.IsLost).IsTrue();
    }

    /// <summary>Verifies that a device that already has its Direct3D device refuses to make another, and goes on working.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryCreate_DeviceAlreadyMade_IsRefused()
    {
        using var device = new Direct3DDevice(0);
        var refused = Throws(() => device.TryCreate(0, Hardware));
        device.Resize(Side, Side);
        device.Present();

        await Assert.That(refused).IsTrue();
        await Assert.That(device.Width).IsEqualTo(Side);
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
            await Assert.That(Throws(() => new Direct3DDevice(destroyed).Dispose())).IsTrue();
            await Assert.That(Throws(static () => new Direct3DDevice(0xDEAD).Dispose())).IsTrue();
        }
    }

    /// <summary>Verifies that the swap chain of a window is told to leave Alt+Enter alone, so the window cannot be switched to full screen behind the app's back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceForAWindow_TurnsOffAltEnter()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var device = new Direct3DDevice((nint)window.WindowHandle);
        using var windowless = new Direct3DDevice(0);

        await Assert.That(device.AssociationResult).IsEqualTo(0);
        await Assert.That(windowless.AssociationResult).IsEqualTo(0);
        await Assert.That(windowless.WindowAssociation()).IsEqualTo((nint)0);

        // Microsoft documents only that GetWindowAssociation succeeds. It does not say the handle comes back after
        // DXGI_MWA_NO_ALT_ENTER: the Windows CI runners (x64 and ARM) and Wine give null, and DXVK's source says Wine's tests show it is always null.
        await Assert.That(() => device.WindowAssociation()).ThrowsNothing();
    }

    /// <summary>Verifies that a device without a window cannot be switched to full screen and reports that it is not in it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceWithoutAWindow_IsNeverFullScreen()
    {
        using var device = new Direct3DDevice(0);

        using (Assert.Multiple())
        {
            await Assert.That(device.SetFullscreen(true)).IsLessThan(0);
            await Assert.That(device.IsFullscreen()).IsFalse();
        }
    }

    /// <summary>
    /// Verifies that an Alt+Enter sent to a window with a swap chain leaves the swap chain windowed, as Wine's own DXGI tests check. It
    /// can switch the display mode if the flag ever failed, so it runs only where <c>HYPERPRESENTATION_ALT_ENTER_TEST</c> is 1 or a
    /// GitHub Actions runner is the host, and skips where the swap chain cannot enter full screen at all.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceForAWindow_IgnoresAltEnter()
    {
        if (!AltEnterTestAllowed)
        {
            Skip.Test($"Alt+Enter could switch the display mode if it worked, so this runs only when {AltEnterVariable} is 1 or on a GitHub Actions runner.");
            return;
        }

        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        using var device = new Direct3DDevice((nint)window.WindowHandle);
        if (device.SetFullscreen(true) < 0)
        {
            Skip.Test("This swap chain cannot enter full screen, so Alt+Enter has nothing to switch.");
            return;
        }

        var wasFullScreen = device.IsFullscreen();
        _ = device.SetFullscreen(false);

        _ = TestNative.PostMessage((nint)window.WindowHandle, SystemKeyDownMessage, ReturnKey, AltEnterKeyData);
        for (var i = 0; i < PumpRounds; i++)
        {
            window.PumpEvents(PumpMilliseconds);
        }

        var afterAltEnter = device.IsFullscreen();
        _ = device.SetFullscreen(false);

        using (Assert.Multiple())
        {
            await Assert.That(wasFullScreen).IsTrue();
            await Assert.That(afterAltEnter).IsFalse();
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
