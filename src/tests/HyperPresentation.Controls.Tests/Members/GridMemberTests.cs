// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a grid keeps its column count between one and sixteen and lines its children up in columns.</summary>
public sealed class GridMemberTests
{
    /// <summary>The window's width.</summary>
    private const int ViewWidth = 900;

    /// <summary>The window's height.</summary>
    private const int ViewHeight = 900;

    /// <summary>The columns a grid has when none are asked for.</summary>
    private const int LabelAndField = 2;

    /// <summary>The most columns a grid has.</summary>
    private const int SixteenColumns = 16;

    /// <summary>The most columns the layout fuzz test uses.</summary>
    private const int MostColumnsTried = 5;

    /// <summary>The most children the layout fuzz test makes.</summary>
    private const int MostChildren = 12;

    /// <summary>The longest text a child gets in the layout fuzz test.</summary>
    private const int LongestText = 12;

    /// <summary>The rounding allowed between columns, as layout works in whole pixels.</summary>
    private const double Rounding = 1;

    /// <summary>Verifies that a new grid has two columns, for a label and its field, and is not uniform.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasALabelColumnAndAFieldColumn()
    {
        using var grid = new Grid();

        using (Assert.Multiple())
        {
            await Assert.That(grid.Columns).IsEqualTo(LabelAndField);
            await Assert.That(grid.IsUniform).IsFalse();
            await Assert.That(Grid.MostColumns).IsEqualTo(SixteenColumns);
        }
    }

    /// <summary>Verifies that a column count below one becomes one, and one above the most becomes the most.</summary>
    /// <param name="asked">The count asked for.</param>
    /// <param name="expected">The count the grid keeps.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(int.MinValue, 1)]
    [Arguments(-3, 1)]
    [Arguments(0, 1)]
    [Arguments(7, 7)]
    [Arguments(16, 16)]
    [Arguments(17, 16)]
    [Arguments(int.MaxValue, 16)]
    public async Task Columns_AreKeptBetweenOneAndSixteen(int asked, int expected)
    {
        using var grid = new Grid { Columns = asked };

        await Assert.That(grid.Columns).IsEqualTo(expected);
    }

    /// <summary>Verifies that any column count is kept between one and the most, and counts already in range are kept as they are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyColumnCount_IsClamped()
    {
        var cases = 0;
        Gen.Int.Sample(
            asked =>
            {
                _ = Interlocked.Increment(ref cases);
                using var grid = new Grid { Columns = asked };
                return grid.Columns == Math.Clamp(asked, 1, Grid.MostColumns);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that children in the same column start at the same left edge, for any column count and any text lengths.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyChildren_LineUpInTheirColumns()
    {
        var cases = 0;
        Gen.Select(Gen.Int[1, MostColumnsTried], Gen.Int[1, LongestText].Array[1, MostChildren]).Sample(
            (columns, lengths) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var grid = new Grid { Columns = columns };
                foreach (var length in lengths)
                {
                    grid.Add(new Label { Text = new('w', length) });
                }

                using var driver = new ElementDriver(grid, ViewWidth, ViewHeight);
                for (var index = columns; index < grid.Children.Count; index++)
                {
                    if (Math.Abs(grid.Children[index].Bounds.X - grid.Children[index - columns].Bounds.X) > Rounding)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that whatever is added and removed, the grid's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new Grid())).IsTrue();

    /// <summary>Verifies that input never leaves the column count out of range or a child detached.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheGridWhole() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Grid { IsUniform = true },
            static grid => grid.Columns >= 1 && grid.Columns <= Grid.MostColumns && grid.Children.All(child => ReferenceEquals(child.Parent, grid)))).IsTrue();
}
