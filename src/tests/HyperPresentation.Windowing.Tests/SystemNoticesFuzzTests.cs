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

    /// <summary>The call that reports preferences.</summary>
    private const int Update = 0;

    /// <summary>The call that raises a notice.</summary>
    private const int Raise = 1;

    /// <summary>The call that closes the notices.</summary>
    private const int Close = 2;

    /// <summary>Makes preferences from a few values of each, so that equal ones happen.</summary>
    private static readonly Gen<SystemPreferences> Preferences =
        Gen.Select(Gen.Int[0, (int)SystemTheme.Dark], Gen.Bool, Gen.Bool, Gen.Int[1, 2], Gen.OneOf(Gen.Const(string.Empty), Gen.Const("en-AU")), Gen.Bool)
            .Select(static (theme, contrast, motion, scale, locale, saving) => new SystemPreferences((SystemTheme)theme, contrast, motion, scale, locale, saving));

    /// <summary>Fuzzes changes, notices and closing: what is heard is each change and each notice made while open, in order.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyCalls_TellWhatHappenedWhileOpen() =>
        Gen.Select(Gen.Int[Update, Close], Preferences, Gen.Int[0, (int)SystemNoticeKind.SessionEnding]).Array[0, MostCalls].Sample(
            static calls =>
            {
                var notices = new SystemNotices(SystemPreferences.Unknown);
                var heard = new List<SystemNotice>();
                var expected = new List<(SystemNoticeKind Kind, SystemPreferences Preferences)>();
                using var watching = notices.Notices.Subscribe(heard.Add);
                var current = SystemPreferences.Unknown;
                var open = true;
                foreach (var (call, preferences, kind) in calls)
                {
                    if (call == Update)
                    {
                        notices.Update(preferences);
                        if (open && preferences != current)
                        {
                            current = preferences;
                            expected.Add((SystemNoticeKind.PreferencesChanged, preferences));
                        }
                    }
                    else if (call == Raise)
                    {
                        var notice = notices.Raise((SystemNoticeKind)kind, null);
                        if (open)
                        {
                            expected.Add(((SystemNoticeKind)kind, current));
                        }

                        if (notice.Kind != (SystemNoticeKind)kind || notice.Preferences != current)
                        {
                            return false;
                        }
                    }
                    else
                    {
                        notices.Dispose();
                        open = false;
                    }
                }

                var same = notices.Preferences == current && heard.Select(static notice => (notice.Kind, notice.Preferences)).SequenceEqual(expected);
                notices.Dispose();
                return same;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes answering: a notice is answered once, with what was last asked of it before then.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyAnswers_TellTheFirstOnce() =>
        Gen.Select(Gen.Int[0, (int)SystemNoticeKind.SessionEnding], Gen.Bool.Array[1, MostCalls]).Sample(
            static (kind, cancels) =>
            {
                var answers = new List<bool>();
                var notice = new SystemNotice((SystemNoticeKind)kind, SystemPreferences.Unknown, answered => answers.Add(answered.Cancel));
                foreach (var cancel in cancels)
                {
                    notice.Cancel = cancel;
                    notice.Answer();
                }

                return answers.Count == 1 && answers[0] == cancels[0] && notice.Cancel == cancels[^1] && notice.Kind == (SystemNoticeKind)kind;
            },
            iter: FuzzCounts.Iterations);

    /// <summary>Fuzzes window states: a change carries them back, and no other event reads as a change.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyEvents_ReadOnlyStateChanges() =>
        Gen.Select(Gen.Int[0, (int)WindowEventKind.DisplaysChanged], Gen.UInt).Sample(
            static (kind, code) =>
            {
                var change = WindowStateEvents.Changed((WindowStates)code);
                var other = new WindowEvent((WindowEventKind)kind, 0, 0, code, 0);
                var isChange = (WindowEventKind)kind == WindowEventKind.StateChanged;
                return WindowStateEvents.TryRead(change, out var carried) && carried == (WindowStates)code
                    && WindowStateEvents.TryRead(other, out var read) == isChange && read == (isChange ? (WindowStates)code : WindowStates.None);
            },
            iter: FuzzCounts.Iterations);
}
