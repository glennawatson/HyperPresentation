// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Controls.Sheets;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a window runs to its close as a task: by pumping where the program owns the loop, and by the system's turns where the system does.</summary>
public sealed class UiWindowRunAsyncTests
{
    /// <summary>The window's width.</summary>
    private const int Width = 400;

    /// <summary>The window's height.</summary>
    private const int Height = 300;

    /// <summary>The longest a run is given to end.</summary>
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    /// <summary>Verifies that a pumped window runs until it closes and gives back a task that is already complete.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpedWindow_RunsUntilItCloses()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = Attach(window);
        window.WhenPumped = ui.Close;
        var run = ui.RunAsync(CancellationToken.None);

        await Assert.That(run.IsCompletedSuccessfully).IsTrue();
        await Assert.That(window.Pumped).IsEqualTo(1);
        await Assert.That(ui.IsOpen).IsFalse();
    }

    /// <summary>Verifies that cancelling closes a pumped window on its own thread, when the pump drains what was posted to it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PumpedWindow_ClosesWhenCancelled()
    {
        using var window = new FakeWindow(Width, Height);
        using var ui = Attach(window);
        using var cancelling = new CancellationTokenSource();
        window.WhenPumped = cancelling.Cancel;
        var run = ui.RunAsync(cancelling.Token);

        await Assert.That(run.IsCompletedSuccessfully).IsTrue();
        await Assert.That(window.Pumped).IsEqualTo(1);
        await Assert.That(window.Woken).IsGreaterThan(0);
        await Assert.That(ui.IsOpen).IsFalse();
    }

    /// <summary>Verifies that a window its system calls is pumped once for each turn, with its own context as the thread's, until it closes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TurnedWindow_PumpsOnceForEachTurn()
    {
        using var turns = new Signal<RxVoid>();
        using var window = new FakeWindow(Width, Height) { TurnsFromSystem = turns };
        using var ui = Attach(window);
        var outside = SynchronizationContext.Current;
        SynchronizationContext? during = null;
        window.WhenPumped = () => during = SynchronizationContext.Current;
        var run = ui.RunAsync(CancellationToken.None);
        var before = window.Pumped;
        turns.OnNext(default);
        turns.OnNext(default);
        var open = run.IsCompleted;
        var pumped = window.Pumped;
        window.WhenPumped = ui.Close;
        turns.OnNext(default);
        await run.WaitAsync(Limit);
        turns.OnNext(default);

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(open).IsFalse();
        await Assert.That(pumped).IsEqualTo(1 + 1);
        await Assert.That(during).IsSameReferenceAs(ui.Context);
        await Assert.That(SynchronizationContext.Current).IsSameReferenceAs(outside);
        await Assert.That(window.Pumped).IsEqualTo(pumped + 1);
        await Assert.That(turns.HasObservers).IsFalse();
    }

    /// <summary>Verifies that a turn after the window closed pumps nothing and completes the run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TurnedWindow_ClosedBetweenTurns_Completes()
    {
        using var turns = new Signal<RxVoid>();
        using var window = new FakeWindow(Width, Height) { TurnsFromSystem = turns };
        using var ui = Attach(window);
        var run = ui.RunAsync(CancellationToken.None);
        ui.Close();
        turns.OnNext(default);
        await run.WaitAsync(Limit);

        await Assert.That(window.Pumped).IsEqualTo(0);
        await Assert.That(ui.IsOpen).IsFalse();
    }

    /// <summary>Verifies that cancelling closes a window its system calls at its next turn, and wakes the system for that turn.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TurnedWindow_ClosesWhenCancelled()
    {
        using var turns = new Signal<RxVoid>();
        using var window = new FakeWindow(Width, Height) { TurnsFromSystem = turns };
        using var ui = Attach(window);
        using var cancelling = new CancellationTokenSource();
        var run = ui.RunAsync(cancelling.Token);
        await cancelling.CancelAsync();
        var woken = window.Woken;
        var open = ui.IsOpen;
        turns.OnNext(default);
        await run.WaitAsync(Limit);

        await Assert.That(woken).IsGreaterThan(0);
        await Assert.That(open).IsTrue();
        await Assert.That(ui.IsOpen).IsFalse();
    }

    /// <summary>Verifies that render loops are threads where the runtime has them and take turns where it has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RenderLoops_FollowWhetherTheRuntimeHasThreads()
    {
        await Assert.That(RenderLoops.For(hasThreads: true)).IsEqualTo(RenderLoopKind.Threads);
        await Assert.That(RenderLoops.For(hasThreads: false)).IsEqualTo(RenderLoopKind.Turns);
        await Assert.That(RenderLoops.Default).IsEqualTo(RenderLoopKind.Threads);
    }

    /// <summary>Opens a window of one label on a platform window.</summary>
    /// <param name="window">The platform window.</param>
    /// <returns>The window.</returns>
    private static UiWindow Attach(FakeWindow window)
    {
        var column = new Column();
        column.Add(new Label { Text = "x" });
        return UiWindow.Attach(window, column, new("Run", 0, 0));
    }
}
