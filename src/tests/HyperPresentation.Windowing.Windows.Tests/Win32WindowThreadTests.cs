// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using PlatformNative = HyperPresentation.Platform.Windows.NativeMethods;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Disposes a Win32 window from a thread other than the one that made it, as an app does when a wait ends on another thread.</summary>
[SupportedOSPlatform("windows")]
public sealed class Win32WindowThreadTests
{
    /// <summary>The slot that holds a window's procedure, GWLP_WNDPROC.</summary>
    private const int ProcedureSlot = -4;

    /// <summary>The longest the window's thread is waited for.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Verifies that no message reaches this library once a window is disposed, though only its own thread can destroy it. A message
    /// that Windows sends as that thread ends would otherwise call managed code the runtime has already left, which ends the process.
    /// </summary>
    /// <param name="cancellationToken">Ends the test early.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_OnAnotherThread_LeavesNoProcedureBehind(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test("Win32 windows are only on Windows.");
            return;
        }

        var made = new TaskCompletionSource<Win32Window>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var leave = new ManualResetEventSlim();
        var owner = new Thread(() =>
        {
            made.SetResult(new(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge()));
            leave.Wait(cancellationToken);
        }) { IsBackground = true };
        owner.Start();

        var window = await made.Task.WaitAsync(Patience, cancellationToken);
        var handle = (nint)window.WindowHandle;
        var during = PlatformNative.GetWindowLongPtr(handle, ProcedureSlot);
        window.Dispose();
        var after = PlatformNative.GetWindowLongPtr(handle, ProcedureSlot);
        leave.Set();
        var ended = owner.Join(Patience);

        await Assert.That(during).IsEqualTo(Win32WindowCallbacks.ProcedureAddress());
        await Assert.That(after).IsNotEqualTo(during);
        await Assert.That(ended).IsTrue();
    }
}
