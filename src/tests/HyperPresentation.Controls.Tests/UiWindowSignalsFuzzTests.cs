// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Hosting;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Fuzzes what a window signals about itself and the system.</summary>
public sealed class UiWindowSignalsFuzzTests
{
    /// <summary>The window's side.</summary>
    private const int Side = 100;

    /// <summary>The most things that happen in one run.</summary>
    private const int MostSteps = 24;

    /// <summary>The step that changes the window's states.</summary>
    private const int States = 0;

    /// <summary>The step that raises a notice.</summary>
    private const int Notice = 3;

    /// <summary>Every state flag at once.</summary>
    private const int EveryState = 15;

    /// <summary>Fuzzes states, displays, preferences and notices in any order: each signal tells its own changes and no others.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnySteps_SignalTheirOwnChanges() =>
        Gen.Select(Gen.Int[States, Notice], Gen.Int[0, EveryState]).Array[0, MostSteps].Sample(
            static steps =>
            {
                using var window = new FakeWindow(Side, Side);
                using var system = new SystemNotices(SystemPreferences.Unknown);
                window.Monitor = system;
                using var ui = UiWindow.Attach(window, new Column(), new("Form", 0, 0));
                var told = new List<string>();
                var expected = new List<string>();
                using var hidden = ui.HiddenChanged.SubscribeSafe(value => told.Add($"hidden {value}"));
                using var displays = ui.DisplaysChanged.SubscribeSafe(_ => told.Add("displays"));
                using var preferences = ui.PreferencesChanged.SubscribeSafe(value => told.Add($"theme {value.Theme}"));
                using var suspending = ui.Suspending.SubscribeSafe(_ => told.Add(nameof(UiWindow.Suspending)));
                using var resumed = ui.Resumed.SubscribeSafe(_ => told.Add(nameof(UiWindow.Resumed)));
                using var ending = ui.SessionEnding.SubscribeSafe(_ => told.Add(nameof(UiWindow.SessionEnding)));
                var model = new Model(window, system, expected);
                foreach (var (step, value) in steps)
                {
                    if (!model.Take(step, value))
                    {
                        return false;
                    }
                }

                return told.SequenceEqual(expected) && ui.Preferences.Theme == model.Theme;
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Does each step to the window and the system, and writes down what it should be heard as.</summary>
    /// <param name="window">The window.</param>
    /// <param name="system">The system's notices.</param>
    /// <param name="expected">What should be heard.</param>
    private sealed class Model(FakeWindow window, SystemNotices system, List<string> expected)
    {
        /// <summary>The step that changes the displays.</summary>
        private const int Displays = 1;

        /// <summary>The step that changes a preference.</summary>
        private const int Prefer = 2;

        /// <summary>Whether the window is hidden.</summary>
        private bool _hidden;

        /// <summary>Gets the theme last reported.</summary>
        internal SystemTheme Theme { get; private set; } = SystemTheme.Unknown;

        /// <summary>Takes one step.</summary>
        /// <param name="step">Which step.</param>
        /// <param name="value">What it carries.</param>
        /// <returns><see langword="true"/> unless a notice went unanswered.</returns>
        internal bool Take(int step, int value)
        {
            switch (step)
            {
                case States:
                {
                    Hide((WindowStates)value);
                    return true;
                }

                case Displays:
                {
                    window.DisplaysChanged.OnNext(default);
                    expected.Add("displays");
                    return true;
                }

                case Prefer:
                {
                    SetTheme((SystemTheme)(value % ((int)SystemTheme.Dark + 1)));
                    return true;
                }

                default:
                {
                    return Tell(value % Notice);
                }
            }
        }

        /// <summary>Changes the window's states.</summary>
        /// <param name="states">The states.</param>
        private void Hide(WindowStates states)
        {
            window.StateChanged.OnNext(states);
            var now = (states & WindowStates.Hidden) != 0;
            if (now == _hidden)
            {
                return;
            }

            _hidden = now;
            expected.Add($"hidden {now}");
        }

        /// <summary>Changes the system's theme.</summary>
        /// <param name="theme">The theme.</param>
        private void SetTheme(SystemTheme theme)
        {
            system.Update(SystemPreferences.Unknown with { Theme = theme });
            if (theme == Theme)
            {
                return;
            }

            Theme = theme;
            expected.Add($"theme {theme}");
        }

        /// <summary>Tells the window that the computer is about to sleep, that it woke, or that the session is ending.</summary>
        /// <param name="news">Which of them.</param>
        /// <returns><see langword="true"/> when the window answered what waits for an answer.</returns>
        private bool Tell(int news)
        {
            if (news == 0)
            {
                system.Resume();
                expected.Add(nameof(UiWindow.Resumed));
                return true;
            }

            var answered = false;
            _ = news == 1 ? system.Suspend(_ => answered = true) : system.EndSession(_ => answered = true);
            expected.Add(news == 1 ? nameof(UiWindow.Suspending) : nameof(UiWindow.SessionEnding));
            return answered;
        }
    }
}
