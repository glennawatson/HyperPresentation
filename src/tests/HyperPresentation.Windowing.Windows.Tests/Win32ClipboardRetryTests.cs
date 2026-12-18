// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks that the Windows clipboard is tried again when another program holds it open for a moment.</summary>
[SupportedOSPlatform("windows")]
public sealed class Win32ClipboardRetryTests
{
    /// <summary>Why a test skips without a desktop.</summary>
    private const string NeedsADesktop = "This session cannot show dialogs to a person.";

    /// <summary>The text copied and read back.</summary>
    private const string Copied = "held for a moment";

    /// <summary>How long the other thread keeps the clipboard open, a small part of the time a copy or a read waits.</summary>
    private static readonly TimeSpan HeldFor = TimeSpan.FromMilliseconds(30);

    /// <summary>How long the other thread tries to open the clipboard before it says it could not.</summary>
    private static readonly TimeSpan OpenWait = TimeSpan.FromSeconds(1);

    /// <summary>Verifies that a copy made while another thread holds the clipboard open is taken once that thread lets it go.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetText_WhileAnotherThreadHoldsTheClipboardBriefly_TakesTheText()
    {
        if (!Win32DialogDriver.CanShowDialogs)
        {
            Skip.Test(NeedsADesktop);
            return;
        }

        using var gate = await ClipboardGate.EnterAsync();
        using var window = new Win32Window(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());
        var handle = (nint)window.WindowHandle;
        var opened = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var letGo = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        new Thread(() => Hold(opened, letGo)) { IsBackground = true }.Start();

        // The copy starts while the other thread holds the clipboard, so it can only be taken by trying again.
        var holding = await opened.Task;
        var taken = holding && Win32Clipboard.SetText(handle, Copied);
        await letGo.Task;

        await Assert.That(holding).IsTrue();
        await Assert.That(taken).IsTrue();
        await Assert.That(Win32Clipboard.GetText(handle)).IsEqualTo(Copied);
    }

    /// <summary>Opens the clipboard on this thread, says whether it did, keeps it for a moment and lets it go. The clipboard belongs to the thread that opened it.</summary>
    /// <param name="opened">Told whether the clipboard was opened.</param>
    /// <param name="letGo">Completed once the clipboard is closed again.</param>
    private static void Hold(TaskCompletionSource<bool> opened, TaskCompletionSource letGo)
    {
        var open = SpinWait.SpinUntil(static () => HyperPresentation.Platform.Windows.NativeMethods.OpenClipboard(0) != 0, OpenWait);
        _ = opened.TrySetResult(open);
        if (open)
        {
            _ = SpinWait.SpinUntil(static () => false, HeldFor);
            _ = HyperPresentation.Platform.Windows.NativeMethods.CloseClipboard();
        }

        _ = letGo.TrySetResult();
    }
}
