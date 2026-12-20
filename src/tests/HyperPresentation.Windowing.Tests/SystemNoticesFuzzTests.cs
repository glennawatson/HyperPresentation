// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Fuzzes the system notices and preferences with calls in any order.</summary>
public sealed class SystemNoticesFuzzTests
{
    /// <summary>The most calls of one run.</summary>
    private const int MostCalls = 24;

    /// <summary>A call on the notices.</summary>
    private enum Call
    {
        /// <summary>Reports preferences.</summary>
        Update = 0,

        /// <summary>Says the computer is about to sleep.</summary>
        Suspend = 1,

        /// <summary>Says the computer woke.</summary>
        Resume = 2,

        /// <summary>Asks the app to end.</summary>
        EndSession = 3,

        /// <summary>Closes the notices.</summary>
        Close = 4,
    }

    /// <summary>Gets preferences made of a few values of each, so that equal ones happen.</summary>
    private static Gen<SystemPreferences> Preferences { get; } =
        Gen.Select(Gen.Int[0, (int)SystemTheme.Dark], Gen.Bool, Gen.Bool, Gen.Int[1, 2], Gen.OneOf(Gen.Const(string.Empty), Gen.Const("en-AU")), Gen.Bool)
            .Select(static (theme, contrast, motion, scale, locale, saving) => new SystemPreferences((SystemTheme)theme, contrast, motion, scale, locale, saving));

    /// <summary>Fuzzes changes, notices and closing: what is heard is each change and each notice made while open, in order.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyCalls_TellWhatHappenedWhileOpen() =>
        Gen.Select(Gen.Enum<Call>(), Preferences).Array[0, MostCalls].Sample(
            static calls =>
            {
                var notices = new SystemNotices(SystemPreferences.Unknown);
                var heard = new List<object>();
                using var preferences = notices.PreferencesChanged.SubscribeSafe(heard.Add);
                using var suspending = notices.Suspending.SubscribeSafe(heard.Add);
                using var resumed = notices.Resumed.SubscribeSafe(_ => heard.Add(Call.Resume));
                using var ending = notices.SessionEnding.SubscribeSafe(heard.Add);
                var expected = new List<object>();
                var current = SystemPreferences.Unknown;
                foreach (var (call, next) in calls)
                {
                    if (call == Call.Close)
                    {
                        notices.Dispose();
                        break;
                    }

                    if (call != Call.Update || next != current)
                    {
                        expected.Add(Make(notices, call, next));
                    }

                    current = call == Call.Update ? next : current;
                }

                notices.Dispose();
                notices.Update(SystemPreferences.Unknown);
                _ = Make(notices, Call.Suspend, current);
                return notices.Preferences == current && heard.SequenceEqual(expected);
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes answering: a notice is answered once, with what was last asked of it before then.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyAnswers_TellTheFirstOnce() =>
        Gen.Bool.Array[1, MostCalls].Sample(
            static cancels =>
            {
                var answers = new List<bool>();
                var notice = new SystemNotice(answered => answers.Add(answered.Cancel));
                foreach (var cancel in cancels)
                {
                    notice.Cancel = cancel;
                    notice.Answer();
                }

                return answers.Count == 1 && answers[0] == cancels[0] && notice.Cancel == cancels[^1];
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Makes a call, and gives what it should be heard as.</summary>
    /// <param name="notices">The notices.</param>
    /// <param name="call">The call.</param>
    /// <param name="preferences">The preferences an update reports.</param>
    /// <returns>The value a subscriber should be given.</returns>
    private static object Make(SystemNotices notices, Call call, SystemPreferences preferences)
    {
        switch (call)
        {
            case Call.Update:
            {
                notices.Update(preferences);
                return preferences;
            }

            case Call.Resume:
            {
                notices.Resume();
                return Call.Resume;
            }

            default:
            {
                return call == Call.Suspend ? notices.Suspend(null) : notices.EndSession(null);
            }
        }
    }
}
