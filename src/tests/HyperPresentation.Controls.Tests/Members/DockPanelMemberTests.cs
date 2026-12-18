// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a dock panel keeps its children in order and stacks the ones docked to the same edge away from it.</summary>
public sealed class DockPanelMemberTests
{
    /// <summary>The window's width.</summary>
    private const int ViewWidth = 700;

    /// <summary>The window's height.</summary>
    private const int ViewHeight = 500;

    /// <summary>The most children the fuzz test docks.</summary>
    private const int MostChildren = 8;

    /// <summary>The rounding allowed between neighbours, as layout works in whole pixels.</summary>
    private const double Rounding = 1;

    /// <summary>Verifies that a child docked nowhere keeps the default side, and the dock side reads back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dock_DefaultsToNoneAndReadsBack()
    {
        using var label = new Label();
        var before = label.Dock;
        label.Dock = DockSide.Right;

        using (Assert.Multiple())
        {
            await Assert.That(before).IsEqualTo(DockSide.None);
            await Assert.That(label.Dock).IsEqualTo(DockSide.Right);
        }
    }

    /// <summary>Verifies that two children docked to the top sit one under the other, in the order they were added.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layout_TwoTopChildren_SitOneUnderTheOther()
    {
        using var panel = new DockPanel();
        var menu = new Label { Text = "Menu", Dock = DockSide.Top };
        var tools = new Label { Text = "Tools", Dock = DockSide.Top };
        panel.Add(menu);
        panel.Add(tools);

        using var driver = new ElementDriver(panel, ViewWidth, ViewHeight);

        await Assert.That(tools.Bounds.Y).IsGreaterThanOrEqualTo(menu.Bounds.Bottom);
    }

    /// <summary>Verifies that whatever is added and removed, the panel's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new DockPanel())).IsTrue();

    /// <summary>Verifies that visible children docked to the top, in any mix of sides, stay in order down the panel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnySides_KeepTopChildrenInOrderDownThePanel()
    {
        var cases = 0;
        Gen.Select(Gen.Enum<DockSide>(), Gen.Bool, static (side, visible) => new DockedChild(side, visible)).Array[1, MostChildren].Sample(
            docks =>
            {
                _ = Interlocked.Increment(ref cases);
                using var panel = new DockPanel();
                var tops = new List<Label>();
                foreach (var dock in docks)
                {
                    var label = new Label { Text = "x", Dock = dock.Side, IsVisible = dock.IsVisible };
                    panel.Add(label);
                    if (dock.Side == DockSide.Top && dock.IsVisible)
                    {
                        tops.Add(label);
                    }
                }

                using var driver = new ElementDriver(panel, ViewWidth, ViewHeight);
                for (var index = 1; index < tops.Count; index++)
                {
                    if (tops[index].Bounds.Y < tops[index - 1].Bounds.Y - Rounding)
                    {
                        return false;
                    }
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
            static () => new DockPanel(),
            static panel => panel.Children.All(child => ReferenceEquals(child.Parent, panel)))).IsTrue();

    /// <summary>The side and visibility of one generated child.</summary>
    /// <param name="Side">The edge it is docked to.</param>
    /// <param name="IsVisible">Whether it is shown.</param>
    private sealed record DockedChild(DockSide Side, bool IsVisible);
}
