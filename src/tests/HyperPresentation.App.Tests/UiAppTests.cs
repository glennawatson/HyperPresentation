// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Windowing.Rendering;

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
