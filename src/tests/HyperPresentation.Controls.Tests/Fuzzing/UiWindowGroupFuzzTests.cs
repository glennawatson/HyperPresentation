// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>
/// Checks a window group against a list of the windows it opened while views open, the user closes windows, subscribers let go,
/// work is posted and the loop runs: every open window is pumped and woken, a closed one is let go with its signal ended, and the
/// rest close with the app's window.
/// </summary>
public sealed class UiWindowGroupFuzzTests
{
    /// <summary>The windows' width.</summary>
    private const int Width = 320;

    /// <summary>The windows' height.</summary>
    private const int Height = 240;

    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 24;

    /// <summary>The text size a restyle sets.</summary>
    private const double LargerText = 14;

    /// <summary>The title the group's windows open with.</summary>
    private const string GroupTitle = "Second";

    /// <summary>Gets the steps of a case.</summary>
    private static Gen<GroupStep[]> Steps { get; } =
        Gen.Select(Gen.Enum<GroupAction>(), Gen.Int[0, MostSteps], static (action, pick) => new GroupStep(action, pick)).Array[0, MostSteps];

    /// <summary>Verifies that the group holds the windows a list says are open through any steps, and closes them with the app's window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Steps_KeepTheWindowsAListWould()
    {
        var cases = 0;
        Steps.Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                return GroupHolds(steps);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies that a group opens nothing before the app attaches a window, and that a failing opener fails the signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Open_FailsWithoutAWindowOrAnOpener()
    {
        var failures = new List<Exception>();
        using var group = new UiWindowGroup(static () => throw new InvalidOperationException("no display"), Options());
        group.Open(new Column(), new CountingDisposable()).SubscribeSafe(static _ => { }, failures.Add).Dispose();
        using var main = new FakeWindow(Width, Height);
        using var ui = group.Attach(main, new Column(), Options(), null);
        group.Open(new Column(), new CountingDisposable()).SubscribeSafe(static _ => { }, failures.Add).Dispose();

        await Assert.That(failures.Count).IsEqualTo(1 + 1);
        await Assert.That(failures[0]).IsTypeOf<InvalidOperationException>();
        await Assert.That(failures[1].Message).IsEqualTo("no display");
        await Assert.That(group.Count).IsEqualTo(1);
        await Assert.That(static () => new UiWindowGroup(null!, Options())).Throws<ArgumentNullException>();
        await Assert.That(static () => new UiWindowGroup(static () => null!, null!)).Throws<ArgumentNullException>();
        await Assert.That(() => group.Open(null!, new CountingDisposable())).Throws<ArgumentNullException>();
        await Assert.That(() => group.Open(new Column(), null!)).Throws<ArgumentNullException>();
        await Assert.That(() => group.Restyle(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that restyling a group restyles every window and keeps each window's own title.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Restyle_KeepsEachTitle()
    {
        var opened = new List<FakeWindow>();
        using var group = new UiWindowGroup(() => Open(opened), Options());
        using var main = new FakeWindow(Width, Height);
        using var ui = group.Attach(main, new Column(), Options() with { Title = "Main" }, null);
        using var shown = group.Open(new Column(), new CountingDisposable()).SubscribeSafe(static _ => { }, static _ => { });
        group.Restyle(Options() with { Title = "Ignored", TextPoints = LargerText });

        await Assert.That(ui.Title).IsEqualTo("Main");
        await Assert.That(ui.Options.TextPoints).IsEqualTo(LargerText);
        await Assert.That(opened[0].Title).IsEqualTo(GroupTitle);
        await Assert.That(group.Options.TextPoints).IsEqualTo(LargerText);
    }

    /// <summary>Gets the options the group's windows open with.</summary>
    /// <returns>The options.</returns>
    private static UiWindowOptions Options() => new(GroupTitle, Width, Height);

    /// <summary>Opens a fake platform window and keeps it.</summary>
    /// <param name="opened">The windows opened so far.</param>
    /// <returns>The window with its bridge.</returns>
    private static AccessibleWindow Open(List<FakeWindow> opened)
    {
        var window = new FakeWindow(Width, Height);
        opened.Add(window);
        return new(window, new RecordingAccessibilityBridge());
    }

    /// <summary>Runs a case's steps against a group and a list of the windows it should hold, checking after each.</summary>
    /// <param name="steps">The steps.</param>
    /// <returns><see langword="true"/> when every check holds.</returns>
    private static bool GroupHolds(GroupStep[] steps)
    {
        var opened = new List<FakeWindow>();
        var shown = new List<ShownWindow>();
        using var group = new UiWindowGroup(() => Open(opened), Options());
        using var main = new FakeWindow(Width, Height);
        using var ui = group.Attach(main, new Column(), Options(), null);
        foreach (var step in steps)
        {
            if (!Apply(group, main, opened, shown, step) || !Matches(group, shown))
            {
                return false;
            }
        }

        // The app's window closing ends the loop and closes every window the group opened.
        main.Raise(new(WindowEventKind.CloseRequested, 0, 0, 0, 0));
        group.Run();
        var closed = shown.ConvertAll(static window => window.State == ShownState.Open ? window with { State = ShownState.Closed } : window);
        return Matches(group, closed) && group.Count == 1 && !group.IsOpen;
    }

    /// <summary>Applies one step, marking in the list what it should do.</summary>
    /// <param name="group">The group.</param>
    /// <param name="main">The app's window.</param>
    /// <param name="opened">The platform windows the group opened, in order.</param>
    /// <param name="shown">The windows the test asked for, in order.</param>
    /// <param name="step">The step.</param>
    /// <returns><see langword="true"/> when what the step checks holds.</returns>
    private static bool Apply(UiWindowGroup group, FakeWindow main, List<FakeWindow> opened, List<ShownWindow> shown, GroupStep step)
    {
        var open = shown.FindIndex(static window => window.State == ShownState.Open) < 0 ? -1 : PickOpen(shown, step.Pick);
        switch (step.Action)
        {
            case GroupAction.Open:
            {
                var owned = new CountingDisposable();
                var watcher = new ClosingWatcher();
                var subscription = group.Open(new Column(), owned).Subscribe(watcher);
                shown.Add(new(opened[^1], owned, watcher, subscription, ShownState.Open));
                return true;
            }

            case GroupAction.UserCloses when open >= 0:
            {
                shown[open].Window.Raise(new(WindowEventKind.CloseRequested, 0, 0, 0, 0));
                group.PumpOnce();
                shown[open] = shown[open] with { State = ShownState.Closed };
                return true;
            }

            case GroupAction.Unsubscribe when open >= 0:
            {
                shown[open].Subscription.Dispose();
                shown[open] = shown[open] with { State = ShownState.LetGo };
                return true;
            }

            case GroupAction.Post:
            {
                return PostRuns(group, main, shown);
            }

            default:
            {
                return PumpReadsAll(group, main, shown);
            }
        }
    }

    /// <summary>Picks one of the open windows.</summary>
    /// <param name="shown">The windows the test asked for.</param>
    /// <param name="pick">The pick.</param>
    /// <returns>The place in the list of an open window.</returns>
    private static int PickOpen(List<ShownWindow> shown, int pick)
    {
        var open = shown.FindAll(static window => window.State == ShownState.Open);
        return shown.IndexOf(open[pick % open.Count]);
    }

    /// <summary>Posts work and checks it woke every open window and ran on the next pump.</summary>
    /// <param name="group">The group.</param>
    /// <param name="main">The app's window.</param>
    /// <param name="shown">The windows the test asked for.</param>
    /// <returns><see langword="true"/> when it did.</returns>
    private static bool PostRuns(UiWindowGroup group, FakeWindow main, List<ShownWindow> shown)
    {
        var open = shown.FindAll(static window => window.State == ShownState.Open);
        var before = main.Woken;
        var each = open.ConvertAll(static window => window.Window.Woken);
        var ran = new CountingDisposable();
        group.Context!.Post(static state => ((CountingDisposable)state!).Dispose(), ran);
        group.PumpOnce();
        for (var i = 0; i < open.Count; i++)
        {
            if (open[i].Window.Woken != each[i] + 1)
            {
                return false;
            }
        }

        return main.Woken == before + 1 && ran.Disposals == 1;
    }

    /// <summary>Pumps the group and checks every open window was read once.</summary>
    /// <param name="group">The group.</param>
    /// <param name="main">The app's window.</param>
    /// <param name="shown">The windows the test asked for.</param>
    /// <returns><see langword="true"/> when they were.</returns>
    private static bool PumpReadsAll(UiWindowGroup group, FakeWindow main, List<ShownWindow> shown)
    {
        var open = shown.FindAll(static window => window.State == ShownState.Open);
        var before = main.Pumped;
        var each = open.ConvertAll(static window => window.Window.Pumped);
        group.PumpOnce();
        for (var i = 0; i < open.Count; i++)
        {
            if (open[i].Window.Pumped != each[i] + 1)
            {
                return false;
            }
        }

        return main.Pumped == before + 1;
    }

    /// <summary>Checks the group against the list.</summary>
    /// <param name="group">The group.</param>
    /// <param name="shown">The windows the test asked for.</param>
    /// <returns><see langword="true"/> when they agree.</returns>
    private static bool Matches(UiWindowGroup group, List<ShownWindow> shown)
    {
        var open = shown.FindAll(static window => window.State == ShownState.Open).Count;
        if (group.Count != 1 + open || group.Context!.WindowCount != 1 + open)
        {
            return false;
        }

        return shown.TrueForAll(static window => window.State switch
        {
            ShownState.Open => !window.Window.IsDisposed && window.Owned.Disposals == 0 && window.Watcher is { Closes: 0, Completions: 0 },
            ShownState.Closed => window.Window.IsDisposed && window.Owned.Disposals == 1 && window.Watcher is { Closes: 1, Completions: 1 },
            _ => window.Window.IsDisposed && window.Owned.Disposals == 1 && window.Watcher is { Closes: 0, Completions: 0 },
        });
    }

    /// <summary>Counts what the signal that opened a window says.</summary>
    private sealed class ClosingWatcher : IObserver<bool>
    {
        /// <summary>Gets the number of closes told.</summary>
        internal int Closes { get; private set; }

        /// <summary>Gets the number of completions.</summary>
        internal int Completions { get; private set; }

        /// <inheritdoc/>
        public void OnCompleted() => Completions++;

        /// <inheritdoc/>
        /// <exception cref="InvalidOperationException">Always, as a window's signal never fails here.</exception>
        public void OnError(Exception error) => throw new InvalidOperationException("A window signal failed.", error);

        /// <inheritdoc/>
        public void OnNext(bool value) => Closes++;
    }

    /// <summary>One step.</summary>
    /// <param name="Action">What it does.</param>
    /// <param name="Pick">Picks the window it acts on.</param>
    private sealed record GroupStep(GroupAction Action, int Pick);

    /// <summary>A window the test asked for.</summary>
    /// <param name="Window">The platform window the group opened.</param>
    /// <param name="Owned">What goes with it.</param>
    /// <param name="Watcher">Its subscriber.</param>
    /// <param name="Subscription">The subscription that opened it.</param>
    /// <param name="State">Where the window is.</param>
    private sealed record ShownWindow(FakeWindow Window, CountingDisposable Owned, ClosingWatcher Watcher, IDisposable Subscription, ShownState State);
}
