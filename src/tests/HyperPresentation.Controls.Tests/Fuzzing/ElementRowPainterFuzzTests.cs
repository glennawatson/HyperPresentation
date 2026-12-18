// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Checks that lists, tables and tile views draw in any size, state and scroll position, and keep their position inside what they hold.</summary>
public sealed class ElementRowPainterFuzzTests
{
    /// <summary>The largest side of the window.</summary>
    private const int MostSide = 160;

    /// <summary>The most rows or tiles.</summary>
    private const int MostRows = 30;

    /// <summary>The largest scroll position tried, which is far past any content; infinite and missing numbers are not scroll positions.</summary>
    private const double FarScroll = 1e9;

    /// <summary>The kinds of view drawn.</summary>
    private enum RowKind
    {
        /// <summary>A table of two columns.</summary>
        Table = 0,

        /// <summary>A table of one column.</summary>
        NarrowTable = 1,

        /// <summary>A tile view.</summary>
        Tiles = 2,
    }

    /// <summary>Gets any state of a control.</summary>
    private static Gen<ControlState> States { get; } = Gen.Int.Select(static bits => (ControlState)bits);

    /// <summary>Verifies a view draws in any state, size and scroll position, leaves its position between the top and the most it can scroll, and draws the same the second time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task Draw_AnyViewStateAndScroll_KeepsTheScrollInsideTheRows()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<RowKind>(), Gen.Int[0, MostRows], Gen.Int[-1, MostRows], Gen.Double[-FarScroll, FarScroll], States, Gen.Int[1, MostSide], Gen.Int[1, MostSide], Gen.Bool).Sample(
            (kind, rows, selected, scroll, state, width, height, multi) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var view = Make(kind, rows, selected, multi);
                using var driver = new ElementDriver(view, width, height);
                view.RowViewState.Scroll = scroll;
                using (var pass = driver.Frame.Backend.BeginFrame())
                {
                    ElementRowPainter.Draw(pass, driver.Host, view, state);
                }

                var most = ElementRows.MostScroll(driver.Host.Look, view);
                var first = view.RowViewState.Scroll;
                using (var pass = driver.Frame.Backend.BeginFrame())
                {
                    ElementRowPainter.Draw(pass, driver.Host, view, state);
                }

                return first >= 0 && first <= most + FuzzNumbers.Tolerance && FuzzNumbers.Near(view.RowViewState.Scroll, first);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThan(0);
    }

    /// <summary>Makes a view of a kind with rows. A list is not drawn here, as it has no rows of its own to scroll.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="rows">How many rows it holds.</param>
    /// <param name="selected">The row to select, which may be none or past the last.</param>
    /// <param name="multi">Whether it takes several selected rows, where it can.</param>
    /// <returns>The view.</returns>
    private static IRowView Make(RowKind kind, int rows, int selected, bool multi)
    {
        string[] names = [.. Enumerable.Range(0, rows).Select(static index => $"Row {index}")];
        return kind switch
        {
            RowKind.Table => new Table { Columns = ["Name", "Other"], Rows = [.. names.Select(static name => (IReadOnlyList<string>)[name, name])], SelectedIndex = selected },
            RowKind.NarrowTable => new Table { Columns = ["Name"], Rows = [.. names.Select(static name => (IReadOnlyList<string>)[name])], SelectedIndex = selected },
            _ => new TileView { Tiles = [.. names.Select(static name => new Tile(name, null))], SelectedIndex = selected, IsMultiSelect = multi },
        };
    }
}
