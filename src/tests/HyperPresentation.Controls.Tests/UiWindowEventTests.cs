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
        var kinds = new List<SystemNoticeKind>();
        var answers = new List<bool>();
        using var watchingHidden = ui.HiddenChanged.SubscribeSafe(hidden.Add);
        using var watchingDisplays = ui.DisplaysChanged.SubscribeSafe(_ => displays++);
        using var watchingPreferences = ui.PreferencesChanged.SubscribeSafe(preferences => themes.Add(preferences.Theme));
        using var watchingNotices = ui.SystemNotices.Subscribe(notice =>
        {
            kinds.Add(notice.Kind);
            notice.Cancel = true;
            if (notice.Kind == SystemNoticeKind.Resumed)
            {
                throw new InvalidOperationException("A handler that fails.");
            }
        });

        window.Raise(WindowStateEvents.Changed(WindowStates.Hidden));
        window.Raise(WindowStateEvents.Changed(WindowStates.Hidden));
        window.Raise(WindowStateEvents.Changed(WindowStates.None));
        window.Raise(new(WindowEventKind.DisplaysChanged, 0, 0, 0, 0));
        system.Update(SystemPreferences.Unknown with { Theme = SystemTheme.Dark });
        _ = system.Raise(SystemNoticeKind.SessionEnding, notice => answers.Add(notice.Cancel));
        _ = system.Raise(SystemNoticeKind.Resumed, notice => answers.Add(notice.Cancel));
        await OnAnotherThread(() => system.Raise(SystemNoticeKind.Suspending, null));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));

        using (Assert.Multiple())
        {
            await Assert.That(hidden).IsEquivalentTo([true, false]);
            await Assert.That(displays).IsEqualTo(1);
            await Assert.That(themes).IsEquivalentTo([SystemTheme.Dark]);
            await Assert.That(ui.Preferences.Theme).IsEqualTo(SystemTheme.Dark);
            await Assert.That(answers).IsEquivalentTo([true, true]);
            await Assert.That(kinds).Contains(SystemNoticeKind.SessionEnding);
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
        using var watching = ui.SystemNotices.Subscribe(_ =>
        {
            raised++;
            ui.Dispose();
        });

        await OnAnotherThread(() =>
        {
            _ = system.Raise(SystemNoticeKind.Suspending, _ => Interlocked.Increment(ref answered));
            _ = system.Raise(SystemNoticeKind.Resumed, _ => Interlocked.Increment(ref answered));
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
        using var watching = ui.SystemNotices.Subscribe(static _ => throw new InsufficientMemoryException());
        var answered = false;

        await OnAnotherThread(() => system.Raise(SystemNoticeKind.Suspending, _ => answered = true));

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
        refuse = false;
        window.Close();

        await Assert.That(open).IsTrue();
        await Assert.That(ui.IsOpen).IsFalse();
        await Assert.That(asked).IsEqualTo(1 + 1);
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

        window.Raise(WindowStateEvents.Changed(WindowStates.None));
        window.IsActive = true;
        window.Raise(WindowStateEvents.Changed(WindowStates.Active));
        window.Raise(WindowStateEvents.Changed(WindowStates.Active));
        window.IsActive = false;
        window.Raise(WindowStateEvents.Changed(WindowStates.None));
        window.Raise(new(WindowEventKind.Exposed, 0, 0, 0, 0));
        window.Scale = Doubled;
        window.Raise(new(WindowEventKind.Resized, Side, Side, 0, 0));
        window.Raise(new(WindowEventKind.Resized, Side, Side, 0, 0));
        window.Scale = 1;
        window.Raise(new(WindowEventKind.Resized, Side, Side, 0, 0));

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
