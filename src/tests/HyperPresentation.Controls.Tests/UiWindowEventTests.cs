// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks what a window of controls tells the app of its own state.</summary>
public sealed class UiWindowEventTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 200;

    /// <summary>The other scale.</summary>
    private const double Doubled = 2;

    /// <summary>Verifies what the window and the system tell reaches the app, on and off the window thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowAndSystem_AreTold()
    {
        using var window = new FakeWindow(Side, Side);
        using var system = new SystemNotices(SystemPreferences.Unknown);
        window.Monitor = system;
        using var ui = UiWindow.Attach(window, new Column(), new("Form", 0, 0));
        var hidden = new List<bool>();
        var displays = 0;
        var themes = new List<SystemTheme>();
        var kinds = new List<string>();
        var answers = new List<bool>();
        using var watchingHidden = ui.HiddenChanged.SubscribeSafe(hidden.Add);
        using var watchingDisplays = ui.DisplaysChanged.SubscribeSafe(_ => displays++);
        using var watchingPreferences = ui.PreferencesChanged.SubscribeSafe(preferences => themes.Add(preferences.Theme));
        using var watchingSleep = ui.Suspending.SubscribeSafe(_ => kinds.Add(nameof(UiWindow.Suspending)));
        using var watchingWake = ui.Resumed.SubscribeSafe(_ => kinds.Add(nameof(UiWindow.Resumed)));
        using var watchingEnd = ui.SessionEnding.Subscribe(notice =>
        {
            kinds.Add(nameof(UiWindow.SessionEnding));
            notice.Cancel = true;
            throw new InvalidOperationException("A handler that fails.");
        });

        window.StateChanged.OnNext(WindowStates.Hidden);
        window.StateChanged.OnNext(WindowStates.Hidden);
        window.StateChanged.OnNext(WindowStates.None);
        window.DisplaysChanged.OnNext(default);
        system.Update(SystemPreferences.Unknown with { Theme = SystemTheme.Dark });
        _ = system.EndSession(notice => answers.Add(notice.Cancel));
        system.Resume();
        await OnAnotherThread(() => _ = system.Suspend(notice => answers.Add(notice.Cancel)));
        _ = ui.Context.Drain();

        using (Assert.Multiple())
        {
            await Assert.That(hidden).IsEquivalentTo([true, false]);
            await Assert.That(displays).IsEqualTo(1);
            await Assert.That(themes).IsEquivalentTo([SystemTheme.Dark]);
            await Assert.That(ui.Preferences.Theme).IsEqualTo(SystemTheme.Dark);
            await Assert.That(answers).IsEquivalentTo([true, false]);
            await Assert.That(kinds).IsEquivalentTo([nameof(UiWindow.SessionEnding), nameof(UiWindow.Resumed), nameof(UiWindow.Suspending)]);
        }
    }

    /// <summary>Verifies a notice still waiting when a handler closes the window is answered and not raised.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoticeAfterTheWindowClosed_IsOnlyAnswered()
    {
        using var window = new FakeWindow(Side, Side);
        using var system = new SystemNotices(SystemPreferences.Unknown);
        window.Monitor = system;
        var ui = UiWindow.Attach(window, new Column(), new("Form", 0, 0));
        var raised = 0;
        var answered = 0;
        using var watching = ui.Suspending.Subscribe(_ =>
        {
            raised++;
            ui.Dispose();
        });

        await OnAnotherThread(() =>
        {
            _ = system.Suspend(_ => Interlocked.Increment(ref answered));
            _ = system.Suspend(_ => Interlocked.Increment(ref answered));
        });
        _ = ui.Context.Drain();

        using (Assert.Multiple())
        {
            await Assert.That(raised).IsEqualTo(1);
            await Assert.That(answered).IsEqualTo(1 + 1);
        }
    }

    /// <summary>Verifies running out of memory in a handler is not carried past, though the notice is still answered.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoticeHandlerOutOfMemory_IsNotCarriedPast()
    {
        using var window = new FakeWindow(Side, Side);
        using var system = new SystemNotices(SystemPreferences.Unknown);
        window.Monitor = system;
        using var ui = UiWindow.Attach(window, new Column(), new("Form", 0, 0));
        using var watching = ui.Suspending.Subscribe(static _ => throw new InsufficientMemoryException());
        var answered = false;

        await OnAnotherThread(() => _ = system.Suspend(_ => answered = true));

        await Assert.That(() => ui.Context.Drain()).Throws<InsufficientMemoryException>();

        await Assert.That(answered).IsTrue();
    }

    /// <summary>Verifies a person's close can be refused, and one not refused closes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CloseRequested_CanBeRefused()
    {
        using var window = new FakeWindow(Side, Side);
        using var ui = UiWindow.Attach(window, new Column(), new("Form", 0, 0));
        var refuse = true;
        var asked = 0;
        using var watching = ui.CloseRequested.SubscribeSafe(request =>
        {
            asked++;
            request.Cancel = refuse;
        });

        window.Close();
        var open = ui.IsOpen;
        var refused = window.ClosesRefused;
        refuse = false;
        window.Close();

        await Assert.That(open).IsTrue();
        await Assert.That(ui.IsOpen).IsFalse();
        await Assert.That(asked).IsEqualTo(1 + 1);

        // The window's system is told of the refusal, and only of that: a page's browser then asks its person whether to leave.
        await Assert.That(refused).IsEqualTo(1);
        await Assert.That(window.ClosesRefused).IsEqualTo(1);
    }

    /// <summary>Verifies the keyboard arriving and leaving, and a new scale, are each told once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ActiveAndScale_AreToldWhenTheyChange()
    {
        using var window = new FakeWindow(Side, Side);
        using var ui = UiWindow.Attach(window, new Column(), new("Form", 0, 0));
        var active = new List<bool>();
        var scales = new List<double>();
        using var watchingActive = ui.ActiveChanged.SubscribeSafe(active.Add);
        using var watchingScale = ui.ScaleChanged.SubscribeSafe(scales.Add);

        window.StateChanged.OnNext(WindowStates.None);
        window.IsActive = true;
        window.StateChanged.OnNext(WindowStates.Active);
        window.StateChanged.OnNext(WindowStates.Active);
        window.IsActive = false;
        window.StateChanged.OnNext(WindowStates.None);
        window.Exposed.OnNext(default);
        window.Scale = Doubled;
        window.Resized.OnNext(new(Side, Side));
        window.Resized.OnNext(new(Side, Side));
        window.Scale = 1;
        window.Resized.OnNext(new(Side, Side));

        await Assert.That(active).IsEquivalentTo([true, false]);
        await Assert.That(scales).IsEquivalentTo([Doubled, 1]);
    }

    /// <summary>
    /// Runs on a thread of its own, as a system's signal does. A pool thread can be the very thread the window was made on, once the test
    /// has given it back.
    /// </summary>
    /// <param name="action">What to run.</param>
    /// <returns>A task that ends once it has run.</returns>
    private static Task OnAnotherThread(Action action) =>
        Task.Factory.StartNew(action, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
}
