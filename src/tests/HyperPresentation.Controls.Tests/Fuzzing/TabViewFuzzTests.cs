// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks moving tabs against a plain list: the order follows the list and the open page stays open.</summary>
public sealed class TabViewFuzzTests
{
    /// <summary>The most pages.</summary>
    private const int MostPages = 6;

    /// <summary>The most moves in a case.</summary>
    private const int MostMoves = 12;

    /// <summary>How far outside the pages a move's target may land.</summary>
    private const int Outside = 2;

    /// <summary>Gets one case: the pages, the page opened first and the moves, including pages from another view and places out of range.</summary>
    private static Gen<TabCase> Cases { get; } = Gen.Int[1, MostPages].SelectMany(static pages => Gen.Select(
        Gen.Int[0, pages - 1],
        Gen.Select(Gen.Int[0, pages], Gen.Int[-Outside, pages + Outside]).Array[0, MostMoves],
        (open, moves) => new TabCase(pages, open, moves)));

    /// <summary>Verifies that every move matches moving the page in a list, refused moves change nothing, and the open page never changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task MoveTab_MatchesAListAndKeepsTheOpenPage()
    {
        var cases = 0;
        Cases.Sample(
            fuzz =>
            {
                _ = Interlocked.Increment(ref cases);
                return Holds(fuzz);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Runs one case against the model.</summary>
    /// <param name="fuzz">The case.</param>
    /// <returns>Whether the view matched the model after every move.</returns>
    private static bool Holds(TabCase fuzz)
    {
        using var view = new TabView();
        var model = new List<TabPage>();
        for (var i = 0; i < fuzz.Pages; i++)
        {
            var page = new TabPage { Header = i.ToString(CultureInfo.InvariantCulture) };
            view.Add(page);
            model.Add(page);
        }

        view.Choose(fuzz.Open);
        var open = model[fuzz.Open];
        using var stranger = new TabPage { Header = "Elsewhere" };
        foreach (var (pick, to) in fuzz.Moves)
        {
            // A pick past the last page is a page from no view, which no move takes.
            var page = pick < model.Count ? model[pick] : stranger;
            var from = model.IndexOf(page);
            var expected = from >= 0 && to >= 0 && to < model.Count && from != to;
            if (view.MoveTab(page, to) != expected)
            {
                return false;
            }

            if (expected)
            {
                model.RemoveAt(from);
                model.Insert(to, page);
            }

            if (!view.Children.SequenceEqual(model) || view.SelectedPage != open)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>One case.</summary>
    /// <param name="Pages">The number of pages.</param>
    /// <param name="Open">The page opened first.</param>
    /// <param name="Moves">The moves: which page, by its place in the model or past the end for a stranger, and where to.</param>
    private sealed record TabCase(int Pages, int Open, (int Pick, int To)[] Moves);
}
