// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a column: its children, its spacing and padding, and that it stacks visible children from top to bottom.</summary>
public sealed class ColumnMemberTests
{
    /// <summary>The height of a child in the example tests.</summary>
    private const double RowHeight = 30;

    /// <summary>The gap between children in the example tests.</summary>
    private const double Gap = 6;

    /// <summary>The padding in the example tests.</summary>
    private const double Inset = 4;

    /// <summary>The width of the window the column is shown in.</summary>
    private const int ViewWidth = 300;

    /// <summary>The height of the window, tall enough for the most children at their tallest.</summary>
    private const int ViewHeight = 900;

    /// <summary>The tallest child the fuzz test makes.</summary>
    private const double TallestChild = 60;

    /// <summary>The widest gap the fuzz test makes.</summary>
    private const double WidestGap = 24;

    /// <summary>The most children the fuzz test makes.</summary>
    private const int MostChildren = 8;

    /// <summary>The rounding allowed between neighbours, as layout works in whole pixels.</summary>
    private const double Rounding = 1;

    /// <summary>Verifies that a column starts empty, is vertical, and uses the look's spacing and its own padding until told otherwise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoChildrenAndTakesTheLooksSpacing()
    {
        using var column = new Column();

        using (Assert.Multiple())
        {
            await Assert.That(column.Orientation).IsEqualTo(Orientation.Vertical);
            await Assert.That(column.Children.Count).IsEqualTo(0);
            await Assert.That(double.IsNaN(column.Spacing)).IsTrue();
            await Assert.That(double.IsNaN(column.Padding)).IsTrue();
        }
    }

    /// <summary>Verifies that spacing and padding read back, and are kept in the column's panel state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SpacingAndPadding_ReadBack()
    {
        using var column = new Column { Spacing = Gap, Padding = Inset };

        using (Assert.Multiple())
        {
            await Assert.That(column.Spacing).IsEqualTo(Gap);
            await Assert.That(column.Padding).IsEqualTo(Inset);
            await Assert.That(column.PanelState.Spacing).IsEqualTo(Gap);
            await Assert.That(column.PanelState.Padding).IsEqualTo(Inset);
        }
    }

    /// <summary>Verifies that a child cannot be added to a second column while it is in the first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Add_ChildAlreadyInAColumn_Throws()
    {
        using var first = new Column();
        using var second = new Column();
        var child = new Label();
        first.Add(child);

        await Assert.That(() => second.Add(child)).Throws<InvalidOperationException>();
        await Assert.That(second.Children.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that visible children are stacked top to bottom with the spacing between them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_StacksChildrenWithTheSpacingBetween()
    {
        using var column = new Column { Spacing = Gap };
        var first = new Label { Text = "First", Height = RowHeight };
        var second = new Label { Text = "Second", Height = RowHeight };
        column.Add(first);
        column.Add(second);

        using var driver = new ElementDriver(column, ViewWidth, ViewHeight);

        using (Assert.Multiple())
        {
            await Assert.That(first.Bounds.Height).IsEqualTo(RowHeight);
            await Assert.That(second.Bounds.Y - first.Bounds.Bottom).IsEqualTo(Gap);
        }
    }

    /// <summary>Verifies that a hidden child takes no room in the stack.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_HiddenChild_TakesNoRoom()
    {
        using var column = new Column { Spacing = Gap };
        var first = new Label { Text = "First", Height = RowHeight };
        var hidden = new Label { Text = "Hidden", Height = RowHeight, IsVisible = false };
        var last = new Label { Text = "Last", Height = RowHeight };
        column.Add(first);
        column.Add(hidden);
        column.Add(last);

        using var driver = new ElementDriver(column, ViewWidth, ViewHeight);

        await Assert.That(last.Bounds.Y - first.Bounds.Bottom).IsEqualTo(Gap);
    }

    /// <summary>Verifies that whatever is added and removed, the column's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new Column())).IsTrue();

    /// <summary>Verifies that children of any height, gap and visibility are laid out in order, none overlapping the one before.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyHeightsAndGaps_StackWithoutOverlap()
    {
        var child = Gen.Select(Gen.Double[1, TallestChild], Gen.Bool, static (height, visible) => new ChildShape(height, visible));
        var cases = 0;
        Gen.Select(child.Array[1, MostChildren], Gen.Double[0, WidestGap]).Sample(
            (shapes, gap) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var column = new Column { Spacing = gap };
                var added = new List<Label>();
                foreach (var shape in shapes)
                {
                    var label = new Label { Text = "x", Height = shape.Height, IsVisible = shape.IsVisible };
                    column.Add(label);
                    added.Add(label);
                }

                using var driver = new ElementDriver(column, ViewWidth, ViewHeight);
                List<Label> shown = [.. added.Where(static label => label.IsVisible)];
                for (var index = 1; index < shown.Count; index++)
                {
                    if (shown[index].Bounds.Y < shown[index - 1].Bounds.Bottom - Rounding)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, pointer input and screen reader questions never leave a child detached from the column.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsEveryChildInTheColumn() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Column(),
            static column => column.Children.All(child => ReferenceEquals(child.Parent, column)))).IsTrue();

    /// <summary>The height and visibility of one generated child.</summary>
    /// <param name="Height">The height asked for.</param>
    /// <param name="IsVisible">Whether the child is shown.</param>
    private sealed record ChildShape(double Height, bool IsVisible);
}
