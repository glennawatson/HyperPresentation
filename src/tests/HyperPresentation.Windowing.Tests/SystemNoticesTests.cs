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

    /// <summary>Verifies only a change of preferences is told, and nothing is told once disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Notices_TellChangesUntilDisposed()
    {
        var notices = new SystemNotices(SystemPreferences.Unknown);
        var heard = new List<SystemNotice>();
        using var subscription = notices.Notices.Subscribe(heard.Add);
        var dark = SystemPreferences.Unknown with { Theme = SystemTheme.Dark };

        notices.Update(SystemPreferences.Unknown);
        notices.Update(dark);
        var raised = notices.Raise(SystemNoticeKind.Suspending, null);
        notices.Dispose();
        notices.Dispose();
        notices.Update(SystemPreferences.Unknown);
        _ = notices.Raise(SystemNoticeKind.Resumed, null);

        using (Assert.Multiple())
        {
            await Assert.That(heard.Count).IsEqualTo(1 + 1);
            await Assert.That(heard[0].Kind).IsEqualTo(SystemNoticeKind.PreferencesChanged);
            await Assert.That(heard[1]).IsSameReferenceAs(raised);
            await Assert.That(raised.Preferences).IsEqualTo(dark);
            await Assert.That(notices.Preferences).IsEqualTo(dark);
        }
    }

    /// <summary>Verifies a notice tells the answer once, with what the app asked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Answer_IsToldOnce()
    {
        var answers = new List<bool>();
        var notice = new SystemNotice(SystemNoticeKind.SessionEnding, SystemPreferences.Unknown, answered => answers.Add(answered.Cancel)) { Cancel = true };

        notice.Answer();
        notice.Answer();

        await Assert.That(answers).IsEquivalentTo([true]);
    }

    /// <summary>Fuzzes preference changes: one notice for each that differs from the one before.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyUpdates_TellEachDifference() =>
        Gen.Bool.Array[0, MostChanges].Sample(
            static changes =>
            {
                using var notices = new SystemNotices(SystemPreferences.Unknown);
                var heard = 0;
                using var subscription = notices.Notices.Subscribe(_ => heard++);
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
                var states = WindowStateEvents.Of(maximized, fullScreen, active, hidden);
                return (states & WindowStates.Maximized) != 0 == maximized && (states & WindowStates.FullScreen) != 0 == fullScreen
                    && (states & WindowStates.Active) != 0 == active && (states & WindowStates.Hidden) != 0 == hidden;
            },
            iter: FuzzCounts.Iterations);
}
