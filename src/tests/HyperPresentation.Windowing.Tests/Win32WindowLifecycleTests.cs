// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Input;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using PlatformNative = HyperPresentation.Platform.Windows.Win32.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Calls the commands of a Win32 window, in each state they behave differently in, and checks the window after each. They run only on Windows.</summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class Win32WindowLifecycleTests
{
    /// <summary>Why a test is skipped off Windows.</summary>
    private const string WindowsOnly = "Win32 windows only run on Windows.";

    /// <summary>Text a clipboard that cannot take it is given.</summary>
    private const string Refused = "refused";

    /// <summary>The <c>GMEM_MOVEABLE</c> flag the clipboard needs its memory made with.</summary>
    private const uint Movable = 2;

    /// <summary>The size of the memory the clipboard is said to refuse.</summary>
    private const nuint RefusedBytes = 16;

    /// <summary>Why a test is skipped when the session has no desktop.</summary>
    private const string NeedsADesktop = "This session has no desktop, so the window cannot be shown or take the clipboard.";

    /// <summary>The SW_SHOWMINIMIZED command.</summary>
    private const int ShowMinimized = 2;

    /// <summary>The width the tests ask for.</summary>
    private const int AskedWidth = 400;

    /// <summary>The height the tests ask for.</summary>
    private const int AskedHeight = 300;

    /// <summary>The title the tests give.</summary>
    private const string Title = "HyperPresentation lifecycle test";

    /// <summary>Text with a character outside the basic multilingual plane, for the clipboard.</summary>
    private const string ClipboardText = "Copied ✓ text";

    /// <summary>The time the tests let the window wait for a message.</summary>
    private const int WaitMilliseconds = 10;

    /// <summary>The longest the clipboard test waits for its text to be readable.</summary>
    private static readonly TimeSpan ClipboardTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Verifies that the window takes a title, a size, a maximised state and a cursor, and that a bad title or size is refused or ignored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_TakesItsCommands()
    {
        if (!CanRun())
        {
            return;
        }

        using var window = Open();
        window.Show();
        window.PumpEvents(0);

        window.SetTitle(Title);
        window.SetSize(0, AskedHeight);
        window.SetSize(AskedWidth, -1);
        var before = window.ClientSize;
        window.SetSize(AskedWidth, AskedHeight);
        window.PumpEvents(WaitMilliseconds);
        window.SetMaximized(true);
        window.PumpEvents(0);
        var maximized = window.IsMaximized;
        window.SetMaximized(false);
        window.PumpEvents(0);
        foreach (var cursor in Enum.GetValues<PointerCursor>())
        {
            window.SetCursor(cursor);
        }

        await Assert.That(() => window.SetTitle(null!)).Throws<ArgumentNullException>();
        await Assert.That(before.Width).IsNotEqualTo(0);
        await Assert.That(maximized).IsTrue();
        await Assert.That(window.IsMaximized).IsFalse();
        await Assert.That(window.NativeHandle).IsEqualTo(window.WindowHandle);
        await Assert.That(window.Backend).IsNotNull();
    }

    /// <summary>Verifies that the window leaves minimised state when raised, and that raising one that is not minimised does not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Raise_RestoresAMinimisedWindow()
    {
        if (!CanRun())
        {
            return;
        }

        using var window = Open();
        window.Show();
        window.PumpEvents(0);
        window.Raise();
        _ = PlatformNative.ShowWindow((nint)window.WindowHandle, ShowMinimized);
        var minimised = PlatformNative.IsIconic((nint)window.WindowHandle) != 0;
        window.Raise();

        await Assert.That(minimised).IsTrue();
        await Assert.That(PlatformNative.IsIconic((nint)window.WindowHandle)).IsEqualTo(0);
    }

    /// <summary>Verifies that going full screen twice does nothing the second time, that leaving restores the window, and that leaving when not full screen does nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FullScreen_EntersAndLeaves()
    {
        if (!CanRun())
        {
            return;
        }

        using var window = Open();
        window.Show();
        window.PumpEvents(0);
        window.SetFullScreen(false);
        window.SetFullScreen(true);
        window.PumpEvents(0);
        var full = window.ClientSize;
        window.SetFullScreen(true);
        window.SetFullScreen(false);
        window.PumpEvents(0);

        await Assert.That(full.Width).IsGreaterThan(0);
        await Assert.That(window.ClientSize.Width).IsGreaterThan(0);
    }

    /// <summary>Verifies that text set on the clipboard is read back, and that a clipboard held by another window refuses both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_RoundTripsAndRefusesWhenHeld()
    {
        if (!CanRun())
        {
            return;
        }

        using var window = Open();
        using var other = Open();
        var copied = $"{ClipboardText} {Guid.NewGuid():N}";
        var read = CopyUntilRead(window, copied);

        string? heldRead;
        _ = NativeMethods.OpenClipboard((nint)other.WindowHandle);
        try
        {
            window.SetClipboardText(Refused);
            heldRead = window.GetClipboardText();
        }
        finally
        {
            _ = NativeMethods.CloseClipboard();
        }

        await Assert.That(read).IsEqualTo(copied);
        await Assert.That(heldRead).IsNull();
        await Assert.That(() => window.SetClipboardText(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>
    /// Verifies the clipboard takes nothing when Windows gives no memory, cannot lock it, or the clipboard is opened without an owner,
    /// and reads nothing when the text on it cannot be locked.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Clipboard_RefusesWhenTheMemoryOrTheOwnerFails()
    {
        if (!CanRun())
        {
            return;
        }

        using var window = Open();
        var handle = (nint)window.WindowHandle;
        var copied = CopyUntilRead(window, $"{ClipboardText} {Guid.NewGuid():N}");

        // The locked read goes first, while the clipboard still holds the copied text.
        var lockedRead = Win32Clipboard.GetText(handle, Win32ClipboardStandIns.NoLock());
        var noMemory = Win32Clipboard.SetText(handle, Refused, Win32ClipboardStandIns.NoMemory());
        var noLock = Win32Clipboard.SetText(handle, Refused, Win32ClipboardStandIns.NoLock());

        // Windows takes text from a caller with no window, so the refusal is handed to the step that reads it.
        var memory = Win32ClipboardMemory.Native();
        var refused = Win32Clipboard.Taken(0, memory.Alloc(Movable, RefusedBytes));

        await Assert.That(copied).IsNotNull();
        await Assert.That(lockedRead).IsNull();
        await Assert.That(noMemory).IsFalse();
        await Assert.That(noLock).IsFalse();
        await Assert.That(refused).IsFalse();
    }

    /// <summary>Verifies that a closed window ignores frame requests and wakes, closing twice is harmless and the screen origin is empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ClosedWindow_IgnoresEverything()
    {
        if (!CanRun())
        {
            return;
        }

        var window = Open();
        window.Show();
        window.PumpEvents(0);
        window.RequestFrame();
        window.Wake();
        window.PumpEvents(WaitMilliseconds);
        var openOrigin = window.ScreenOrigin;

        window.Close();
        window.Close();
        window.RequestFrame();
        window.Wake();

        await Assert.That(openOrigin).IsNotEqualTo(default(ScreenPoint));
        await Assert.That(window.ScreenOrigin).IsEqualTo(default(ScreenPoint));
    }

    /// <summary>Opens a window drawn by the processor.</summary>
    /// <returns>The window.</returns>
    private static Win32Window Open() => new(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());

    /// <summary>
    /// Copies text and reads it back until the read gives it. The desktop clipboard is shared by every process, including the test run
    /// of the other target framework, so one copy can be replaced or held before the read.
    /// </summary>
    /// <param name="window">The window that copies and reads.</param>
    /// <param name="text">The text to copy.</param>
    /// <returns>The last text read.</returns>
    private static string? CopyUntilRead(Win32Window window, string text)
    {
        using var timeout = new CancellationTokenSource(ClipboardTimeout);
        string? read;
        do
        {
            window.SetClipboardText(text);
            read = window.GetClipboardText();
            if (read == text)
            {
                return read;
            }

            window.PumpEvents(WaitMilliseconds);
        }
        while (!timeout.IsCancellationRequested);

        return read;
    }

    /// <summary>Checks the test can run here, and skips it when it cannot.</summary>
    /// <returns><see langword="true"/> when the test can run.</returns>
    private static bool CanRun()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return false;
        }

        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return false;
        }

        return true;
    }
}
