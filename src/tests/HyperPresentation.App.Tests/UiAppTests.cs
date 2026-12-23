// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;

namespace HyperPresentation.App.Tests;

/// <summary>Checks that the app entry point runs a tree in a window and closes it again.</summary>
public sealed class UiAppTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 320;

    /// <summary>The window's height.</summary>
    private const int Height = 200;

    /// <summary>Verifies that a window run as a task is read until it closes and then disposed, and that no window is refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RunUntilClosedAsync_RunsThenDisposesTheWindow()
    {
        var window = new FakeWindow(Width, Height);
        var ui = UiApp.Attach(new(window, window), new Label { Text = "Ready" }, Options());
        window.WhenPumped = ui.Close;

        await UiApp.RunUntilClosedAsync(ui, CancellationToken.None);

        using (Assert.Multiple())
        {
            await Assert.That(window.Pumped).IsEqualTo(1);
            await Assert.That(ui.IsOpen).IsFalse();
            await Assert.That(window.IsDisposed).IsTrue();
            await Assert.That(static () => UiApp.RunUntilClosedAsync(null!, CancellationToken.None)).Throws<ArgumentNullException>();
        }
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

    /// <summary>Gets the options the test windows open with.</summary>
    /// <returns>The options.</returns>
    private static UiWindowOptions Options() => new("UiApp tests", Width, Height);
}
