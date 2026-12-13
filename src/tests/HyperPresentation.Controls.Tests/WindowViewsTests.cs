// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a bound view opens in a window of its own through its window's group, and each way it cannot.</summary>
public sealed class WindowViewsTests
{
    /// <summary>The windows' width.</summary>
    private const int Width = 320;

    /// <summary>The windows' height.</summary>
    private const int Height = 240;

    /// <summary>The title the view's layout gives.</summary>
    private const string ViewTitle = "Second view";

    /// <summary>Verifies that a view opens in a new window with its layout's title, and the signal ends once the user closes it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_OpensTheViewInANewWindow()
    {
        var opened = new List<FakeWindow>();
        using var group = new UiWindowGroup(() => Open(opened), new("Group", Width, Height));
        using var main = new FakeWindow(Width, Height);
        using var anchor = new Column();
        using var ui = group.Attach(main, anchor, new("Main", Width, Height), null);
        var bindings = new CountingDisposable();
        var root = new Column();
        var answers = new List<bool>();
        var ended = 0;

        using var shown = WindowViews.Show(anchor, () => Titled(root, bindings)).SubscribeSafe(answers.Add, static _ => { }, () => ended++);
        var title = opened[0].Title;
        opened[0].Raise(new(WindowEventKind.CloseRequested, 0, 0, 0, 0));
        group.PumpOnce();

        await Assert.That(title).IsEqualTo(ViewTitle);
        await Assert.That(answers).IsEquivalentTo([true]);
        await Assert.That(ended).IsEqualTo(1);
        await Assert.That(bindings.Disposals).IsEqualTo(1);
        await Assert.That(opened[0].IsDisposed).IsTrue();
        await Assert.That(root.ElementState.Host).IsNull();
    }

    /// <summary>Verifies that a view asked for from an element in no window, or in a window that opens no others, fails the signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_FailsWithoutAnOpener()
    {
        var failures = new List<Exception>();
        using var alone = new Column();
        WindowViews.Show(alone, static () => new(new Column(), new CountingDisposable())).SubscribeSafe(static _ => { }, failures.Add).Dispose();

        using var window = new FakeWindow(Width, Height);
        using var single = new Column();
        using var ui = UiWindow.Attach(window, single, new("Single", Width, Height));
        WindowViews.Show(single, static () => new(new Column(), new CountingDisposable())).SubscribeSafe(static _ => { }, failures.Add).Dispose();

        await Assert.That(failures.Count).IsEqualTo(1 + 1);
        await Assert.That(failures.TrueForAll(static failure => failure is InvalidOperationException)).IsTrue();
        await Assert.That(static () => WindowViews.Show(null!, static () => null!)).Throws<ArgumentNullException>();
        await Assert.That(() => WindowViews.Show(alone, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a view that cannot be built fails the signal and opens no window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Show_FailsWhenTheViewCannotBeBuilt()
    {
        var opened = new List<FakeWindow>();
        var failures = new List<Exception>();
        using var group = new UiWindowGroup(() => Open(opened), new("Group", Width, Height));
        using var main = new FakeWindow(Width, Height);
        using var anchor = new Column();
        using var ui = group.Attach(main, anchor, new("Main", Width, Height), null);

        WindowViews.Show(anchor, static () => throw new InvalidOperationException("no view")).SubscribeSafe(static _ => { }, failures.Add).Dispose();

        await Assert.That(failures.Count).IsEqualTo(1);
        await Assert.That(failures[0].Message).IsEqualTo("no view");
        await Assert.That(opened).IsEmpty();
        await Assert.That(group.Count).IsEqualTo(1);
    }

    /// <summary>Makes a bound view whose layout gives a title before the tree is in a window, as a generated view does.</summary>
    /// <param name="root">The view's tree.</param>
    /// <param name="bindings">Stands for the view's bindings.</param>
    /// <returns>The bound view.</returns>
    private static BoundView Titled(Column root, CountingDisposable bindings)
    {
        var titles = WindowTitles.Follow(root, Signal.Return<string?>(ViewTitle), static _ => { });
        return new(root, new MultipleDisposable { titles, bindings });
    }

    /// <summary>Opens a fake platform window and keeps it.</summary>
    /// <param name="opened">The windows opened so far.</param>
    /// <returns>The window with its bridge.</returns>
    private static AccessibleWindow Open(List<FakeWindow> opened)
    {
        var window = new FakeWindow(Width, Height);
        opened.Add(window);
        return new(window, new RecordingAccessibilityBridge());
    }
}
