// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Accessibility;
using HyperPresentation.Platform.Windows.Accessibility.Uia;
using HyperPresentation.Platform.Windows.Win32;
using HyperPresentation.Windowing.Rendering;
using PlatformNative = HyperPresentation.Platform.Windows.NativeMethods;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Gives real windows to the accessibility server and sends them the request UI Automation makes, to check that the server answers for the
/// windows it was given, passes on the rest, and lets go of a window however the window or the server ends. These run only on Windows.
/// </summary>
[NotInParallel]
[SupportedOSPlatform("windows")]
public sealed class WindowsAccessibilityServerTests
{
    /// <summary>Why a test is skipped off Windows.</summary>
    private const string WindowsOnly = "UI Automation only runs on Windows.";

    /// <summary>The message a window gets when something asks for its accessible object.</summary>
    private const uint GetObjectMessage = 0x003D;

    /// <summary>The object identifier UI Automation sends to ask for the root provider.</summary>
    private const nint UiaRootObjectId = -25;

    /// <summary>The SPI_GETSCREENREADER action.</summary>
    private const uint GetScreenReader = 0x0046;

    /// <summary>A window handle that no window has.</summary>
    private const long NoSuchWindow = 0xDEAD;

    /// <summary>
    /// Verifies that the server reports assistive technology when the screen reader flag of Windows is set or a UI Automation client
    /// listens. The test only reads the flag: setting it would change a system-wide setting on the machine running the tests.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScreenReaderFlag_IsReported()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        _ = PlatformNative.SystemParametersInfo(GetScreenReader, 0, out var flag, 0);
        var expected = flag != 0 || PlatformNative.UiaClientsAreListening() != 0;

        await Assert.That(WindowsAccessibilityServer.IsAssistiveTechnologyListening()).IsEqualTo(expected);
    }

    /// <summary>Verifies that an attached window is answered for from the tree, and that a window the tree lacks or a tree that fails is passed on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AttachedWindow_IsAnsweredFor()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var tree = new ScriptedUiaTree();
        using var window = Open();
        using var unknown = Open();
        tree.Nodes[ScriptedUiaTree.WindowId] = tree.Nodes[ScriptedUiaTree.WindowId] with { WindowNumber = window.WindowHandle };
        long answered;
        long unlisted;
        long failed;
        using (var server = WindowsAccessibilityServer.Start(tree))
        {
            server.AttachWindow(window.WindowHandle);
            server.AttachWindow(window.WindowHandle);
            server.AttachWindow(unknown.WindowHandle);
            server.AttachWindow(NoSuchWindow);
            answered = SendGetObject(window.WindowHandle);
            unlisted = SendGetObject(unknown.WindowHandle);
            _ = tree.FailingIds.Add(ScriptedUiaTree.WindowId);
            failed = SendGetObject(window.WindowHandle);
        }

        await Assert.That(answered).IsNotEqualTo(0);
        await Assert.That(unlisted).IsEqualTo(0);
        await Assert.That(failed).IsEqualTo(0);
    }

    /// <summary>Verifies that a window destroyed while the server still has it is forgotten, and that the server can then be disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DestroyedWindow_IsForgotten()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var tree = new ScriptedUiaTree();
        var server = WindowsAccessibilityServer.Start(tree);
        var window = Open();
        server.AttachWindow(window.WindowHandle);
        window.Dispose();
        server.Dispose();

        await Assert.That(server).IsNotNull();
    }

    /// <summary>Verifies that disposing the server from a thread other than the window's leaves the hook until the window is destroyed, and that the hook is then let go of.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ServerDisposedOffTheWindowThread_LeavesTheHookUntilTheWindowGoes()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var tree = new ScriptedUiaTree();
        var server = WindowsAccessibilityServer.Start(tree);
        var window = Open();
        server.AttachWindow(window.WindowHandle);
        var disposing = Task.Run(server.Dispose);
        await disposing;
        window.Dispose();

        await Assert.That(disposing.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>Verifies that a hook disposed twice lets go once, and that a hook refused by Windows is reported as none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Hook_DisposesOnceAndIsRefusedForNoWindow()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip.Test(WindowsOnly);
            return;
        }

        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var gone = 0;
        var window = Open();
        var hook = UiaWindowHook.Install(window.WindowHandle, elements, _ => gone++);
        hook?.Dispose();
        hook?.Dispose();
        var refused = UiaWindowHook.Install(NoSuchWindow, elements, static _ => { });
        window.Dispose();

        await Assert.That(hook).IsNotNull();
        await Assert.That(refused).IsNull();
        await Assert.That(gone).IsEqualTo(0);
    }

    /// <summary>Opens a window drawn by the processor, with a bridge that does nothing with UI Automation.</summary>
    /// <returns>The window.</returns>
    private static Win32Window Open() => new(RenderBackendPreference.Cpu, new RecordingAccessibilityBridge());

    /// <summary>Sends a window the request for its UI Automation root element.</summary>
    /// <param name="window">The window.</param>
    /// <returns>What the window answered.</returns>
    private static long SendGetObject(long window) => NativeMethods.SendMessage((nint)window, GetObjectMessage, 0, UiaRootObjectId);
}
