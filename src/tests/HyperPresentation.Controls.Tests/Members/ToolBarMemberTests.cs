// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a tool bar holds its commands in a row, and flows them to another row only when asked.</summary>
public sealed class ToolBarMemberTests
{
    /// <summary>The window's width, too narrow for all the commands on one row.</summary>
    private const int NarrowWidth = 120;

    /// <summary>The window's height.</summary>
    private const int ViewHeight = 300;

    /// <summary>The number of commands in the layout test.</summary>
    private const int Commands = 6;

    /// <summary>Verifies that a tool bar runs left to right, does not wrap, and starts empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_IsAHorizontalRowThatDoesNotWrap()
    {
        using var bar = new ToolBar();

        using (Assert.Multiple())
        {
            await Assert.That(bar.Orientation).IsEqualTo(Orientation.Horizontal);
            await Assert.That(bar.Wrap).IsFalse();
            await Assert.That(bar.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a wrapping bar puts commands that do not fit on a lower row, and one that does not wrap moves them into its menu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Wrap_PutsCommandsThatDoNotFitOnALowerRow()
    {
        using var wrapping = new ToolBar { Wrap = true };
        using var single = new ToolBar();
        for (var index = 0; index < Commands; index++)
        {
            wrapping.Add(new Button { Text = $"Command {index}" });
            single.Add(new Button { Text = $"Command {index}" });
        }

        using var wrappingDriver = new ElementDriver(wrapping, NarrowWidth, ViewHeight);
        using var singleDriver = new ElementDriver(single, NarrowWidth, ViewHeight);

        using (Assert.Multiple())
        {
            await Assert.That(wrapping.Children[Commands - 1].Bounds.Y).IsGreaterThan(wrapping.Children[0].Bounds.Y);
            await Assert.That(single.Children[Commands - 1].Bounds.Width).IsEqualTo(0);
            await Assert.That(single.More.Width).IsGreaterThan(0);
        }
    }

    /// <summary>Verifies that whatever is added and removed, the bar's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new ToolBar())).IsTrue();

    /// <summary>Verifies that input never changes whether the bar wraps, or detaches a command from it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheCommandsInTheBar() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new ToolBar { Wrap = true },
            static bar => bar.Wrap && bar.Children.All(child => ReferenceEquals(child.Parent, bar)))).IsTrue();
}
