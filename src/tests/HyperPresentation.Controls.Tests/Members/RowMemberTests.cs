// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a row: its children, and that it lays them out left to right with a spacer taking the spare room.</summary>
public sealed class RowMemberTests
{
    /// <summary>The width of a child in the example tests.</summary>
    private const double CellWidth = 70;

    /// <summary>The window's width.</summary>
    private const int ViewWidth = 800;

    /// <summary>The window's height.</summary>
    private const int ViewHeight = 120;

    /// <summary>The widest child the fuzz test makes.</summary>
    private const double WidestChild = 90;

    /// <summary>The most children the fuzz test makes.</summary>
    private const int MostChildren = 6;

    /// <summary>The rounding allowed between neighbours, as layout works in whole pixels.</summary>
    private const double Rounding = 1;

    /// <summary>Verifies that a row lays its children out horizontally.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsHorizontalAndEmpty()
    {
        using var row = new Row();

        using (Assert.Multiple())
        {
            await Assert.That(row.Orientation).IsEqualTo(Orientation.Horizontal);
            await Assert.That(row.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that removing a child hands back true once, and false the second time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Remove_ChildTwice_AnswersTrueThenFalse()
    {
        using var row = new Row();
        var child = new Label();
        row.Add(child);

        var first = row.Remove(child);
        var second = row.Remove(child);
        child.Dispose();

        using (Assert.Multiple())
        {
            await Assert.That(first).IsTrue();
            await Assert.That(second).IsFalse();
            await Assert.That(row.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a spacer between two children pushes the second to the row's right edge.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_SpacerBetweenChildren_PushesTheLastToTheRightEdge()
    {
        using var row = new Row();
        var left = new Label { Text = "Left", Width = CellWidth };
        var right = new Label { Text = "Right", Width = CellWidth };
        row.Add(left);
        row.Add(new Spacer());
        row.Add(right);

        using var driver = new ElementDriver(row, ViewWidth, ViewHeight);
        var content = ElementLayout.ContentOf(driver.Host.Look, row, row.Bounds);

        using (Assert.Multiple())
        {
            await Assert.That(left.Bounds.X).IsEqualTo(content.X);
            await Assert.That(right.Bounds.Right).IsEqualTo(content.Right);
        }
    }

    /// <summary>Verifies that whatever is added and removed, the row's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new Row())).IsTrue();

    /// <summary>Verifies that children of any width, with a spacer among them, are placed left to right without overlap.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWidths_PlaceChildrenLeftToRightWithoutOverlap()
    {
        var cases = 0;
        Gen.Select(Gen.Double[1, WidestChild].Array[1, MostChildren], Gen.Int[0, MostChildren]).Sample(
            (widths, spacerAt) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var row = new Row();
                var labels = new List<Label>();
                for (var index = 0; index < widths.Length; index++)
                {
                    if (index == spacerAt)
                    {
                        row.Add(new Spacer());
                    }

                    var label = new Label { Text = "x", Width = widths[index] };
                    row.Add(label);
                    labels.Add(label);
                }

                using var driver = new ElementDriver(row, ViewWidth, ViewHeight);
                for (var index = 1; index < labels.Count; index++)
                {
                    if (labels[index].Bounds.X < labels[index - 1].Bounds.Right - Rounding)
                    {
                        return false;
                    }
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that keys, pointer input and screen reader questions never leave a child detached from the row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsEveryChildInTheRow() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Row(),
            static row => row.Children.All(child => ReferenceEquals(child.Parent, row)))).IsTrue();
}
