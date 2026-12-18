// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a wrap panel keeps its children in order and wraps them inside its width, whatever size they ask for.</summary>
public sealed class WrapPanelMemberTests
{
    /// <summary>The widest child the fuzz test makes.</summary>
    private const double WidestChild = 100;

    /// <summary>The width of a child in the example test, small enough for two to share a row.</summary>
    private const double SmallChild = 50;

    /// <summary>The narrowest window the fuzz test uses, wide enough for the widest child.</summary>
    private const int NarrowestView = 140;

    /// <summary>The widest window the fuzz test uses.</summary>
    private const int WidestView = 600;

    /// <summary>The height of the window.</summary>
    private const int ViewHeight = 600;

    /// <summary>The most children the fuzz test makes.</summary>
    private const int MostChildren = 14;

    /// <summary>The rounding allowed at an edge, as layout works in whole pixels.</summary>
    private const double Rounding = 1;

    /// <summary>Verifies that a wrap panel lays out left to right and starts empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsHorizontalAndEmpty()
    {
        using var panel = new WrapPanel();

        using (Assert.Multiple())
        {
            await Assert.That(panel.Orientation).IsEqualTo(Orientation.Horizontal);
            await Assert.That(panel.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that children that fit stay on one row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_ChildrenThatFit_ShareOneRow()
    {
        using var panel = new WrapPanel();
        var first = new Label { Text = "One", Width = SmallChild };
        var second = new Label { Text = "Two", Width = SmallChild };
        panel.Add(first);
        panel.Add(second);

        using var driver = new ElementDriver(panel, WidestView, ViewHeight);

        await Assert.That(second.Bounds.Y).IsEqualTo(first.Bounds.Y);
    }

    /// <summary>Verifies that whatever is added and removed, the panel's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new WrapPanel())).IsTrue();

    /// <summary>Verifies that children of any width in a window of any width stay inside the panel, and later children never sit above earlier rows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyWidths_WrapInsideThePanel()
    {
        var cases = 0;
        Gen.Select(Gen.Double[1, WidestChild].Array[1, MostChildren], Gen.Int[NarrowestView, WidestView]).Sample(
            (widths, view) =>
            {
                _ = Interlocked.Increment(ref cases);
                using var panel = new WrapPanel();
                foreach (var width in widths)
                {
                    panel.Add(new Label { Text = "x", Width = width });
                }

                using var driver = new ElementDriver(panel, view, ViewHeight);
                var previousTop = panel.Bounds.Y;
                foreach (var child in panel.Children)
                {
                    if (child.Bounds.Right > panel.Bounds.Right + Rounding || child.Bounds.Y < previousTop - Rounding)
                    {
                        return false;
                    }

                    previousTop = child.Bounds.Y;
                }

                return true;
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that input never leaves a child detached from the panel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsEveryChildInThePanel() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new WrapPanel(),
            static panel => panel.Children.All(child => ReferenceEquals(child.Parent, panel)))).IsTrue();
}
