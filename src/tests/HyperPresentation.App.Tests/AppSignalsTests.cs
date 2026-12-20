// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.App.Lifecycle;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.App.Tests;

/// <summary>Checks what an app hears about its window and the system through <see cref="AppSignals"/>.</summary>
public sealed class AppSignalsTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 100;

    /// <summary>The most steps of a fuzzed run.</summary>
    private const int MostSteps = 12;

    /// <summary>The step that says the computer is about to sleep.</summary>
    private const int Sleep = 0;

    /// <summary>The step that says the computer woke.</summary>
    private const int Wake = 1;

    /// <summary>The step that asks the app to end.</summary>
    private const int End = 2;

    /// <summary>Verifies hidden, shown and display events reach the app's signals.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_PassesOnHiddenAndDisplays()
    {
        var platform = new FakeWindow(Side, Side);
        using var window = UiWindow.Attach(platform, new Label(), new("T", Side, Side));
        using var signals = new AppSignals();
        var hidden = new List<bool>();
        var displays = 0;
        using var first = signals.HiddenChanged.Subscribe(hidden.Add);
        using var second = signals.DisplaysChanged.Subscribe(_ => displays++);
        signals.Watch(window);

        platform.StateChanged.OnNext(WindowStates.Hidden);
        platform.StateChanged.OnNext(WindowStates.Hidden | WindowStates.Active);
        platform.StateChanged.OnNext(WindowStates.Active);
        platform.DisplaysChanged.OnNext(default);

        await Assert.That(hidden).IsEquivalentTo([true, false]);
        await Assert.That(displays).IsEqualTo(1);
    }

    /// <summary>Verifies each notice reaches its signal, the preferences are kept and an end of session can be refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_PassesOnEachNotice()
    {
        using var monitor = new SystemNotices(SystemPreferences.Unknown);
        var platform = new FakeWindow(Side, Side) { Monitor = monitor };
        using var window = UiWindow.Attach(platform, new Label(), new("T", Side, Side));
        using var signals = new AppSignals();
        var heard = new List<string>();
        var preferences = new List<SystemPreferences>();
        using var sleep = signals.Suspending.Subscribe(_ => heard.Add(nameof(AppSignals.Suspending)));
        using var wake = signals.Resumed.Subscribe(_ => heard.Add(nameof(AppSignals.Resumed)));
        using var end = signals.SessionEnding.Subscribe(notice =>
        {
            heard.Add(nameof(AppSignals.SessionEnding));
            notice.Cancel = true;
        });
        using var changed = signals.PreferencesChanged.Subscribe(preferences.Add);
        signals.Watch(window);
        var dark = SystemPreferences.Unknown with { Theme = SystemTheme.Dark };
        var answered = 0;

        monitor.Update(dark);
        _ = monitor.Suspend(_ => answered++);
        monitor.Resume();
        var ending = monitor.EndSession(null);

        await Assert.That(heard).IsEquivalentTo([nameof(AppSignals.Suspending), nameof(AppSignals.Resumed), nameof(AppSignals.SessionEnding)]);
        await Assert.That(preferences).IsEquivalentTo([dark]);
        await Assert.That(signals.Preferences).IsEqualTo(dark);
        await Assert.That(window.Preferences).IsEqualTo(dark);
        await Assert.That(ending.Cancel).IsTrue();
        await Assert.That(answered).IsEqualTo(1);
    }

    /// <summary>Verifies a window that hears nothing gives unknown preferences.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_AWindowThatHearsNothing_KnowsNothing()
    {
        using var window = UiWindow.Attach(new FakeWindow(Side, Side), new Label(), new("T", Side, Side));
        using var signals = new AppSignals();

        signals.Watch(window);

        await Assert.That(signals.Preferences).IsEqualTo(SystemPreferences.Unknown);
    }

    /// <summary>Verifies a notice raised on another thread reaches the app on the window thread, at the next pump.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_ANoticeFromAnotherThread_ArrivesOnTheWindowThread()
    {
        using var monitor = new SystemNotices(SystemPreferences.Unknown);
        var platform = new FakeWindow(Side, Side) { Monitor = monitor };
        using var window = UiWindow.Attach(platform, new Label(), new("T", Side, Side));
        using var signals = new AppSignals();
        var threads = new List<int>();
        using var subscription = signals.Suspending.Subscribe(_ => threads.Add(Environment.CurrentManagedThreadId));
        signals.Watch(window);
        var here = Environment.CurrentManagedThreadId;
        var other = new Thread(() => _ = monitor.Suspend(null));

        other.Start();
        other.Join();
        var before = threads.Count;
        window.Pump(0);

        await Assert.That(before).IsEqualTo(0);
        await Assert.That(threads).IsEquivalentTo([here]);
    }

    /// <summary>Fuzzes notices in any order: each reaches the app once, in the order raised.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyNotices_ArriveInOrder() =>
        Gen.Int[Sleep, End].Array[0, MostSteps].Sample(
            static kinds =>
            {
                using var monitor = new SystemNotices(SystemPreferences.Unknown);
                var platform = new FakeWindow(Side, Side) { Monitor = monitor };
                using var window = UiWindow.Attach(platform, new Label(), new("T", Side, Side));
                using var signals = new AppSignals();
                var heard = new List<int>();
                using var sleep = signals.Suspending.Subscribe(_ => heard.Add(Sleep));
                using var wake = signals.Resumed.Subscribe(_ => heard.Add(Wake));
                using var end = signals.SessionEnding.Subscribe(_ => heard.Add(End));
                signals.Watch(window);
                foreach (var kind in kinds)
                {
                    Tell(monitor, kind);
                }

                return heard.SequenceEqual(kinds);
            },
            iter: FuzzCounts.CostlyIterations,
            threads: 1);

    /// <summary>Tells the app one thing.</summary>
    /// <param name="monitor">The system.</param>
    /// <param name="step">What to tell.</param>
    private static void Tell(SystemNotices monitor, int step)
    {
        if (step == Wake)
        {
            monitor.Resume();
            return;
        }

        _ = step == Sleep ? monitor.Suspend(null) : monitor.EndSession(null);
    }
}
