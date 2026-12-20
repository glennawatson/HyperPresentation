// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks the notices a system monitor sends, and the states a window reports.</summary>
public sealed class SystemNoticesTests
{
    /// <summary>The most changes of preferences in one fuzzed case.</summary>
    private const int MostChanges = 8;

    /// <summary>Verifies each kind of news has its own observable, only a change of preferences is told, and nothing is told once disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Notices_TellTheirOwnNewsUntilDisposed()
    {
        var notices = new SystemNotices(SystemPreferences.Unknown);
        var preferences = new List<SystemPreferences>();
        var suspending = new List<SystemNotice>();
        var ending = new List<SystemNotice>();
        var resumed = 0;
        using var watchingPreferences = notices.PreferencesChanged.SubscribeSafe(preferences.Add);
        using var watchingSuspending = notices.Suspending.SubscribeSafe(suspending.Add);
        using var watchingResumed = notices.Resumed.SubscribeSafe(_ => resumed++);
        using var watchingEnding = notices.SessionEnding.SubscribeSafe(ending.Add);
        var dark = SystemPreferences.Unknown with { Theme = SystemTheme.Dark };

        notices.Update(SystemPreferences.Unknown);
        notices.Update(dark);
        var sleep = notices.Suspend(null);
        notices.Resume();
        var end = notices.EndSession(null);
        notices.Dispose();
        notices.Dispose();
        notices.Update(SystemPreferences.Unknown);
        notices.Resume();
        _ = notices.Suspend(null);
        _ = notices.EndSession(null);

        using (Assert.Multiple())
        {
            await Assert.That(preferences).IsEquivalentTo([dark]);
            await Assert.That(suspending).IsEquivalentTo([sleep]);
            await Assert.That(resumed).IsEqualTo(1);
            await Assert.That(ending).IsEquivalentTo([end]);
            await Assert.That(notices.Preferences).IsEqualTo(dark);
        }
    }

    /// <summary>Verifies each observable ends when the monitor is disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_EndsEveryObservable()
    {
        var notices = new SystemNotices(SystemPreferences.Unknown);
        var ended = new List<string>();
        using var preferences = notices.PreferencesChanged.Subscribe(static _ => { }, static _ => { }, () => ended.Add(nameof(SystemNotices.PreferencesChanged)));
        using var suspending = notices.Suspending.Subscribe(static _ => { }, static _ => { }, () => ended.Add(nameof(SystemNotices.Suspending)));
        using var resumed = notices.Resumed.Subscribe(static _ => { }, static _ => { }, () => ended.Add(nameof(SystemNotices.Resumed)));
        using var ending = notices.SessionEnding.Subscribe(static _ => { }, static _ => { }, () => ended.Add(nameof(SystemNotices.SessionEnding)));

        notices.Dispose();

        await Assert.That(ended).IsEquivalentTo(
            [nameof(SystemNotices.PreferencesChanged), nameof(SystemNotices.Suspending), nameof(SystemNotices.Resumed), nameof(SystemNotices.SessionEnding)]);
    }

    /// <summary>Verifies a notice tells the answer once, with what the app asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Answer_IsToldOnce()
    {
        var answers = new List<bool>();
        var notice = new SystemNotice(answered => answers.Add(answered.Cancel)) { Cancel = true };

        notice.Answer();
        notice.Answer();

        await Assert.That(answers).IsEquivalentTo([true]);
    }

    /// <summary>Fuzzes preference changes: one value for each that differs from the one before.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyUpdates_TellEachDifference() =>
        Gen.Bool.Array[0, MostChanges].Sample(
            static changes =>
            {
                using var notices = new SystemNotices(SystemPreferences.Unknown);
                var heard = 0;
                using var subscription = notices.PreferencesChanged.SubscribeSafe(_ => heard++);
                var last = false;
                var expected = 0;
                foreach (var saving in changes)
                {
                    notices.Update(SystemPreferences.Unknown with { PowerSaving = saving });
                    expected += saving == last ? 0 : 1;
                    last = saving;
                }

                return heard == expected;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes the window states: each flag is set exactly when asked for.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyStates_AreThoseAskedFor() =>
        Gen.Select(Gen.Bool, Gen.Bool, Gen.Bool, Gen.Bool).Sample(
            static (maximized, fullScreen, active, hidden) =>
            {
                var states = WindowStateFlags.Of(maximized, fullScreen, active, hidden);
                return (states & WindowStates.Maximized) != 0 == maximized && (states & WindowStates.FullScreen) != 0 == fullScreen
                    && (states & WindowStates.Active) != 0 == active && (states & WindowStates.Hidden) != 0 == hidden;
            },
            iter: FuzzCounts.Iterations);
}
