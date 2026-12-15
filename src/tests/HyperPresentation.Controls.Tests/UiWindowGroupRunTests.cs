// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a window group's loop: it reads until the app's windows close, and reports a window that cannot show its tree.</summary>
public sealed class UiWindowGroupRunTests
{
    /// <summary>The width of the windows.</summary>
    private const int Width = 320;

    /// <summary>The height of the windows.</summary>
    private const int Height = 240;

    /// <summary>Verifies the loop reads the app's window until it closes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Run_ReadsUntilTheAppWindowCloses()
    {
        using var group = new UiWindowGroup(static () => throw new InvalidOperationException("no display"), Options());
        using var main = new FakeWindow(Width, Height);
        using var ui = group.Attach(main, new Column(), Options(), null);
        main.WhenPumped = main.Close;

        group.Run();
        group.PumpOnce();

        using (Assert.Multiple())
        {
            await Assert.That(main.Pumped).IsEqualTo(1);
            await Assert.That(group.IsOpen).IsFalse();
        }
    }

    /// <summary>Verifies a tree the new window refuses closes that window and fails the signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_RefusedTree_ClosesTheNewWindow()
    {
        var opened = new FakeWindow(Width, Height);
        using var group = new UiWindowGroup(() => new AccessibleWindow(opened, opened), Options());
        using var main = new FakeWindow(Width, Height);
        using var ui = group.Attach(main, new Column(), Options(), null);
        var taken = new Label();
        using var parent = new Column();
        parent.Add(taken);
        using var host = ElementHost.Attach(parent, ui.Host.Look);
        var failures = new List<Exception>();

        using var shown = group.Open(taken, new CountingDisposable()).SubscribeSafe(static _ => { }, failures.Add);

        using (Assert.Multiple())
        {
            await Assert.That(failures).HasSingleItem();
            await Assert.That(opened.IsDisposed).IsTrue();
            await Assert.That(group.Count).IsEqualTo(1);
        }
    }

    /// <summary>Gets the options the windows open with.</summary>
    /// <returns>The options.</returns>
    private static UiWindowOptions Options() => new("Group", Width, Height);
}
