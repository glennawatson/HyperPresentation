// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a table keeps its current row inside its rows, signals the rows the user chooses, and turns its sort order round on a second click.</summary>
public sealed class TableMemberTests
{
    /// <summary>The most rows the fuzz test makes.</summary>
    private const int MostRows = 8;

    /// <summary>The most steps in one fuzz case.</summary>
    private const int MostSteps = 20;

    /// <summary>The place of the second row.</summary>
    private const int SecondRow = 1;

    /// <summary>The place of the third row.</summary>
    private const int ThirdRow = 2;

    /// <summary>The heading of the first example column.</summary>
    private const string Name = "Name";

    /// <summary>The heading of the second example column.</summary>
    private const string Size = "Size";

    /// <summary>What a step does.</summary>
    private enum Target
    {
        /// <summary>Sets the rows.</summary>
        SetRows = 0,

        /// <summary>Sets the current row from code.</summary>
        SetSelected = 1,

        /// <summary>Chooses a row as the user would.</summary>
        Choose = 2,
    }

    /// <summary>Verifies that a new table has no rows and no current row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoRowsAndNoCurrentRow()
    {
        using var table = new Table();

        using (Assert.Multiple())
        {
            await Assert.That(table.RowCount).IsEqualTo(0);
            await Assert.That(table.SelectedIndex).IsEqualTo(-1);
            await Assert.That(table.SortColumn).IsEqualTo(-1);
        }
    }

    /// <summary>Verifies that a current row set from code is held inside the rows and signals nothing.</summary>
    /// <param name="asked">The row asked for.</param>
    /// <param name="expected">The row kept.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(int.MinValue, -1)]
    [Arguments(-1, -1)]
    [Arguments(SecondRow, SecondRow)]
    [Arguments(ThirdRow, ThirdRow)]
    [Arguments(int.MaxValue, ThirdRow)]
    public async Task SelectedIndex_IsHeldInsideTheRows(int asked, int expected)
    {
        using var table = new Table { Rows = ThreeRows() };
        var signals = 0;
        using var watch = table.SelectedIndexChanged.SubscribeSafe(_ => signals++);

        table.SelectedIndex = asked;

        using (Assert.Multiple())
        {
            await Assert.That(table.SelectedIndex).IsEqualTo(expected);
            await Assert.That(signals).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that choosing a row signals once, and choosing it again or a row that is not there signals nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Choose_SignalsEachNewRowOnce()
    {
        using var table = new Table { Rows = ThreeRows() };
        var seen = new List<int>();
        using var watch = table.SelectedIndexChanged.SubscribeSafe(seen.Add);

        table.Choose(SecondRow);
        table.Choose(SecondRow);
        table.Choose(ThirdRow + 1);
        table.Choose(-1);

        await Assert.That(seen).IsEquivalentTo([SecondRow]);
    }

    /// <summary>Verifies that fewer rows pull the current row back to the last one, and no rows clear it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Rows_Shortened_PullTheCurrentRowBack()
    {
        using var table = new Table { Rows = ThreeRows() };
        table.Choose(ThirdRow);

        table.Rows = [[Name]];
        var onlyRow = table.SelectedIndex;
        table.Rows = null!;

        using (Assert.Multiple())
        {
            await Assert.That(onlyRow).IsEqualTo(0);
            await Assert.That(table.SelectedIndex).IsEqualTo(-1);
        }
    }

    /// <summary>Verifies that sorting by a heading signals its order, and the same heading again turns the order round.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SortBy_TheSameHeadingTwice_TurnsTheOrderRound()
    {
        using var table = new Table { Columns = [Name, Size] };
        var seen = new List<TableSort>();
        using var watch = table.Sorted.SubscribeSafe(seen.Add);

        table.SortBy(1);
        table.SortBy(1);
        table.SortBy(0);
        table.SortBy(table.Columns.Count);

        await Assert.That(seen).IsEquivalentTo([new TableSort(1, false), new TableSort(1, true), new TableSort(0, false)]);
    }

    /// <summary>Verifies that Enter opens only a current row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activate_OpensOnlyTheCurrentRow()
    {
        using var table = new Table { Rows = ThreeRows() };
        var seen = new List<int>();
        using var watch = table.Activated.SubscribeSafe(seen.Add);

        table.Activate();
        table.Choose(SecondRow);
        table.Activate();

        await Assert.That(seen).IsEquivalentTo([SecondRow]);
    }

    /// <summary>Verifies that after any rows, settings and choices, the current row is inside the rows and each change the user made was signalled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySteps_KeepTheCurrentRowInsideTheRows()
    {
        var step = Gen.Select(Gen.Enum<Target>(), Gen.Int[0, MostRows], PropertyValues.Int, static (which, count, number) => new Step(which, count, number));
        var cases = 0;
        step.Array[0, MostSteps].Sample(
            steps =>
            {
                _ = Interlocked.Increment(ref cases);
                using var table = new Table();
                var signals = new List<int>();
                using var watch = table.SelectedIndexChanged.SubscribeSafe(signals.Add);
                var expectedSignals = new List<int>();
                var rows = 0;
                var current = -1;
                var asked = -1;
                foreach (var step in steps)
                {
                    switch (step.Which)
                    {
                        case Target.SetRows:
                        {
                            table.Rows = Enumerable.Range(0, step.Count).Select(static row => (IReadOnlyList<string>)[$"Row {row}"]).ToArray();
                            rows = step.Count;

                            // A row set while there were none is taken by the first rows to arrive.
                            current = Math.Min(asked >= 0 ? asked : current, rows - 1);
                            asked = rows > 0 ? -1 : asked;
                            break;
                        }

                        case Target.SetSelected:
                        {
                            table.SelectedIndex = step.Number;
                            current = Math.Clamp(step.Number, -1, rows - 1);
                            asked = rows == 0 ? step.Number : -1;
                            break;
                        }

                        default:
                        {
                            table.Choose(step.Number);
                            if (step.Number >= 0 && step.Number < rows && step.Number != current)
                            {
                                current = step.Number;
                                expectedSignals.Add(current);
                            }

                            break;
                        }
                    }

                    if (table.SelectedIndex != current || table.SelectedIndex < -1 || table.SelectedIndex >= Math.Max(rows, 1))
                    {
                        return false;
                    }
                }

                return signals.SequenceEqual(expectedSignals);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that after any run of heading clicks the sort column is a column that exists or none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyHeadingClicks_LeaveTheSortColumnOnAColumnOrNone()
    {
        var cases = 0;
        PropertyValues.Int.Array[0, MostSteps].Sample(
            columns =>
            {
                _ = Interlocked.Increment(ref cases);
                using var table = new Table { Columns = [Name, Size] };
                foreach (var column in columns)
                {
                    table.SortBy(column);
                    if (table.SortColumn < -1 || table.SortColumn >= table.Columns.Count)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys and clicks keep the current row inside the rows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheCurrentRowInsideTheRows() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Table { Columns = [Name, Size], Rows = ThreeRows() },
            static table => table.SelectedIndex >= -1 && table.SelectedIndex < table.RowCount)).IsTrue();

    /// <summary>Makes three rows of two cells.</summary>
    /// <returns>The rows.</returns>
    private static IReadOnlyList<string>[] ThreeRows() => [[Name, Size], ["Report", "12"], ["Notes", "3"]];

    /// <summary>One step: what it does, and the number of rows or the row it uses.</summary>
    /// <param name="Which">What it does.</param>
    /// <param name="Count">The number of rows to set.</param>
    /// <param name="Number">The row to use.</param>
    private sealed record Step(Target Which, int Count, int Number);
}
