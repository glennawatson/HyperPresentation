// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;
using Microsoft.Extensions.Logging.Abstractions;

namespace HyperPresentation.App.Tests;

/// <summary>Checks that the app entry point opens the platform's window for a tree and closes it again.</summary>
public sealed class UiAppTests
{
    /// <summary>The app id the windows open with.</summary>
    private const string AppId = "hyperpresentation-app-tests";

    /// <summary>The window's width.</summary>
    private const int Width = 320;

    /// <summary>The window's height.</summary>
    private const int Height = 200;

    /// <summary>Verifies an empty app id is refused before any window opens.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_RefusesAnEmptyId()
    {
        using var content = new Column();

        await Assert.That(() => UiApp.Open(string.Empty, content, Options())).Throws<ArgumentException>();
    }

    /// <summary>Verifies a tree opens in a native window drawn on the CPU, and the window closes when disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_RunsTheTreeInANativeWindow()
    {
        if (!HasDisplay())
        {
            Skip.Test("Native windows are only opened by tests on Windows, never on a developer's desktop.");
            return;
        }

        var label = new Label { Text = "Hello" };
        var content = new Column();
        content.Add(label);
        using (var window = UiApp.Open(AppId, content, Options(), RenderBackendPreference.Cpu))
        {
            await Assert.That(window.Host.Content).IsSameReferenceAs(content);
        }

        await Assert.That(label.Text).IsEqualTo("Hello");
    }

    /// <summary>Verifies a window that cannot take its tree is closed again and the error reaches the caller.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_ClosesTheWindowWhenTheTreeIsRefused()
    {
        if (!HasDisplay())
        {
            Skip.Test("Native windows are only opened by tests on Windows, never on a developer's desktop.");
            return;
        }

        await Assert.That(static () => UiApp.Open(AppId, null!, Options(), RenderBackendPreference.Cpu)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a tree runs in the platform window it is given, which is read until it closes and then disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_RunsTheTreeUntilTheWindowCloses()
    {
        var window = new FakeWindow(Width, Height);
        var ui = UiApp.Attach(new(window, window), new Label { Text = "Ready" }, Options());
        window.WhenPumped = ui.Close;

        UiApp.RunUntilClosed(ui);

        using (Assert.Multiple())
        {
            await Assert.That(window.Pumped).IsEqualTo(1);
            await Assert.That(ui.IsOpen).IsFalse();
            await Assert.That(window.IsDisposed).IsTrue();
        }
    }

    /// <summary>Verifies that a tree the window refuses, here one already inside another tree, closes the platform window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_RefusedTree_ClosesTheWindow()
    {
        var window = new FakeWindow(Width, Height);
        var label = new Label { Text = "Taken" };
        using var parent = new Column();
        Panels.Add(parent, label);

        using (Assert.Multiple())
        {
            await Assert.That(() => UiApp.Attach(new(window, window), label, Options())).Throws<InvalidOperationException>();
            await Assert.That(window.IsDisposed).IsTrue();
        }
    }

    /// <summary>Verifies that Windows takes Win32 windows, macOS takes Cocoa windows, and every other system takes Linux windows.</summary>
    /// <param name="isWindows">Whether the app runs on Windows.</param>
    /// <param name="isMacOS">Whether the app runs on macOS.</param>
    /// <param name="expected">The platform expected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, false, NativePlatform.Windows)]
    [Arguments(false, true, NativePlatform.MacOS)]
    [Arguments(false, false, NativePlatform.Linux)]
    public async Task Choose_PicksThePlatformsWindows(bool isWindows, bool isMacOS, NativePlatform expected) =>
        await Assert.That(UiApp.Choose(isWindows, isMacOS)).IsEqualTo(expected);

    /// <summary>Verifies that an app built for a plain .NET target refuses to open a window on macOS, whose windows need a macOS target.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PlatformWindows_RefusesMacOSOnAPlainTarget() =>
        await Assert.That(static () => PlatformWindows.Open(NativePlatform.MacOS, "app", RenderBackendPreference.Cpu, NullLogger.Instance))
            .Throws<PlatformNotSupportedException>();

    /// <summary>Gets the options the test windows open with.</summary>
    /// <returns>The options.</returns>
    private static UiWindowOptions Options() => new("UiApp tests", Width, Height);

    /// <summary>
    /// Tells whether a window can open without showing on someone's desktop. Only Windows qualifies, where these tests run on CI
    /// runners and the test VM. On Linux the platform picks the session's real Wayland or X11 display, and macOS windows need the
    /// main thread, which a test runner does not give tests.
    /// </summary>
    /// <returns><see langword="true"/> when a window can open.</returns>
    private static bool HasDisplay() => OperatingSystem.IsWindows();
}
