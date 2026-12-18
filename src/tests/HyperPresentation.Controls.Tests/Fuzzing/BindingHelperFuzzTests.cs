// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Binding;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks the small binding helpers that hold the latest owner, translated texts and a window's theme against models of them.</summary>
public sealed class BindingHelperFuzzTests
{
    /// <summary>The side of the frame the windows are drawn in.</summary>
    private const int Side = 16;

    /// <summary>The most texts in a list.</summary>
    private const int MostTexts = 5;

    /// <summary>The most steps in a case.</summary>
    private const int MostSteps = 16;

    /// <summary>The case in which the failure handler is missing.</summary>
    private const int NoHandler = 2;

    /// <summary>The case in which nothing is missing.</summary>
    private const int NoneMissing = 3;

    /// <summary>The number of different texts, so that repeats are common.</summary>
    private const int TextKinds = 3;

    /// <summary>Gets the theme kinds that can be asked for, with those that name no theme.</summary>
    private static Gen<ThemeKind> Themes => Gen.Int[-1, (int)ThemeKind.System + 1].Select(static number => (ThemeKind)number);

    /// <summary>Verifies the latest owner starts as nothing and keeps whatever it was last given, including nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyOwners_KeepOnlyTheLatest()
    {
        var checkedCases = 0;
        Gen.Int.Nullable().Array[0, MostSteps].Sample(
            owners =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var latest = new LatestOwner<string>();
                var text = new LatestOwner<int?>();
                var first = latest.Owner is null;
                foreach (var owner in owners)
                {
                    latest.Owner = owner?.ToString(System.Globalization.CultureInfo.InvariantCulture)!;
                    text.Owner = owner;
                    if (latest.Owner != owner?.ToString(System.Globalization.CultureInfo.InvariantCulture) || text.Owner != owner)
                    {
                        return false;
                    }
                }

                return first && (owners.Length > 0 || (latest.Owner is null && text.Owner is null));
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Verifies a list of translated texts applies a copy of every text when started and after every change that happens once started, and never for an unchanged text.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTranslations_AreAppliedAsTheModelSays()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Int[1, MostTexts], Gen.Int[0, TextKinds].Array[1, MostSteps], Gen.Int[0, MostSteps]).Sample(
            (count, picks, startAt) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                string[] texts = [.. Enumerable.Range(0, count).Select(static number => $"text {number}")];
                var applied = new List<string[]>();
                var list = new TranslatedList(texts, applied.Add);
                var model = (string[])texts.Clone();
                var expected = new List<string[]>();
                var started = false;
                Array.Fill(texts, "changed after the list was made");
                for (var step = 0; step < picks.Length; step++)
                {
                    if (step == startAt)
                    {
                        list.Start();
                        started = true;
                        expected.Add((string[])model.Clone());
                    }

                    var index = picks[step] % count;
                    var translated = $"translated {picks[step]}";
                    list.Take(index, translated);
                    if (model[index] == translated)
                    {
                        continue;
                    }

                    model[index] = translated;
                    if (started)
                    {
                        expected.Add((string[])model.Clone());
                    }
                }

                return applied.Count == expected.Count && applied.Zip(expected).All(static pair => pair.First.SequenceEqual(pair.Second)) && AppliedArraysAreCopies(applied);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>
    /// Verifies a theme asked for before a tree is in a window waits for the window, and then and later themes reach the window, each
    /// signalled once when it changes; a theme asked for under a parent waits for nothing.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyThemes_ReachTheWindowTheTreeIsIn()
    {
        var checkedCases = 0;
        Gen.Select(Themes.Array[0, MostSteps], Gen.Int[0, MostSteps], Gen.Bool).Sample(
            (themes, attachAt, underParent) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                return FollowsThemes(themes, attachAt, underParent);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies following themes needs a tree, a signal and a failure handler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyMissingPart_IsRefusedWhenFollowingThemes()
    {
        var checkedCases = 0;
        Gen.Int[0, NoneMissing].Sample(
            missing =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                using var root = new Column();
                using var signal = new Signal<ThemeKind>();
                try
                {
                    using var following = WindowThemes.Follow(missing == 0 ? null! : root, missing == 1 ? null! : signal, missing == NoHandler ? null! : static _ => { });
                    return missing == NoneMissing;
                }
                catch (ArgumentNullException)
                {
                    return missing < NoneMissing;
                }
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Checks that the arrays handed to the apply action are separate from the list, so changing one changes nothing else.</summary>
    /// <param name="applied">The arrays handed over, in order.</param>
    /// <returns><see langword="true"/> when no two share an array.</returns>
    private static bool AppliedArraysAreCopies(List<string[]> applied) => applied.Distinct().Count() == applied.Count;

    /// <summary>Runs a theme model against a real window.</summary>
    /// <param name="themes">The themes asked for, in order.</param>
    /// <param name="attachAt">The number of themes asked for before the tree goes into a window.</param>
    /// <param name="underParent">Whether the followed element is a child of the top element.</param>
    /// <returns><see langword="true"/> when the window ends with the theme the model says, having been signalled as often.</returns>
    private static bool FollowsThemes(ThemeKind[] themes, int attachAt, bool underParent)
    {
        using var frame = new CpuFrame(Side, Side);
        using var top = new Column();
        using var child = new Column();
        top.Add(child);
        using var signal = new Signal<ThemeKind>();
        var failures = new List<Exception>();
        using var following = WindowThemes.Follow(underParent ? child : top, signal, failures.Add);
        var model = new ThemeModel(underParent);
        for (var step = 0; step < themes.Length; step++)
        {
            if (step == attachAt)
            {
                model.Attach(top, frame);
            }

            signal.OnNext(themes[step]);
            model.Ask(themes[step]);
        }

        if (attachAt == themes.Length)
        {
            model.Attach(top, frame);
        }

        var matches = model.Matches() && failures.Count == 0;
        model.Dispose();
        return matches;
    }

    /// <summary>The theme a window should have, worked out by hand beside the real window.</summary>
    /// <param name="underParent">Whether the followed element has a parent, so that its themes can wait for nothing.</param>
    private sealed class ThemeModel(bool underParent) : IDisposable
    {
        /// <summary>The themes the window signalled.</summary>
        private readonly List<ThemeKind> _signalled = [];

        /// <summary>The themes the window should have signalled.</summary>
        private readonly List<ThemeKind> _expected = [];

        /// <summary>The window, or <see langword="null"/> before the tree is put in one.</summary>
        private ElementHost? _host;

        /// <summary>What watches the window's signal.</summary>
        private IDisposable? _watching;

        /// <summary>The theme the window should have now.</summary>
        private ThemeKind? _current;

        /// <summary>The theme that waits for a window.</summary>
        private ThemeKind? _waiting;

        /// <summary>Puts the tree in a window.</summary>
        /// <param name="top">The top element.</param>
        /// <param name="frame">The frame the window draws in.</param>
        public void Attach(Column top, CpuFrame frame)
        {
            _host = ElementHost.Attach(top, TestLook.For(frame.Shapes));
            _watching = _host.ThemeChanged.SubscribeSafe(_signalled.Add);

            // The waiting theme is given inside Attach, before the window can be watched, so it is not signalled to this watcher.
            _current = _waiting;
        }

        /// <summary>Records a theme being asked for.</summary>
        /// <param name="theme">The theme.</param>
        public void Ask(ThemeKind theme)
        {
            if (_host is not null)
            {
                Take(theme);
                return;
            }

            if (!underParent)
            {
                _waiting = theme;
            }
        }

        /// <summary>Tells whether the window ended as the model says.</summary>
        /// <returns><see langword="true"/> when its theme and its signals match.</returns>
        public bool Matches() => (_host is null || _host.Theme == _current) && _signalled.SequenceEqual(_expected);

        /// <inheritdoc/>
        public void Dispose()
        {
            _watching?.Dispose();
            _host?.Dispose();
        }

        /// <summary>Takes a theme into the window, expecting a signal when it changes.</summary>
        /// <param name="theme">The theme.</param>
        private void Take(ThemeKind theme)
        {
            if (_current == theme)
            {
                return;
            }

            _current = theme;
            _expected.Add(theme);
        }
    }
}
