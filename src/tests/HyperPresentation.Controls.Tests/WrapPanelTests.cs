// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks that a wrap panel keeps its children on one row while they fit and starts new rows when they do not.</summary>
public sealed class WrapPanelTests
{
    /// <summary>The narrow window width.</summary>
    private const int Narrow = 160;

    /// <summary>The wide window width.</summary>
    private const int Wide = 1_200;

    /// <summary>The height of the window.</summary>
    private const int Height = 400;

    /// <summary>The number of children.</summary>
    private const int Count = 6;

    /// <summary>Checks the rows at a wide and a narrow width.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Children_WrapWhenNarrow()
    {
        using var panel = new WrapPanel();
        var below = new Label { Text = "Below" };
        using var column = new Column();
        column.Add(panel);
        column.Add(below);
        for (var i = 0; i < Count; i++)
        {
            panel.Add(new Button { Text = $"Choice {i}" });
        }

        using var driver = new ElementDriver(column, Wide, Height);
        var first = panel.Children[0].Bounds;
        var last = panel.Children[Count - 1].Bounds;
        var wideHeight = panel.Bounds.Height;
        driver.Resize(Narrow, Height);
        driver.Layout();

        await Assert.That(last.Y).IsEqualTo(first.Y);
        await Assert.That(panel.Children[Count - 1].Bounds.Y).IsGreaterThan(panel.Children[0].Bounds.Y);
        await Assert.That(panel.Bounds.Height).IsGreaterThan(wideHeight);
        await Assert.That(below.Bounds.Y).IsGreaterThanOrEqualTo(panel.Bounds.Bottom);
        for (var i = 0; i < Count; i++)
        {
            await Assert.That(panel.Children[i].Bounds.Right).IsLessThanOrEqualTo(panel.Bounds.Right);
        }
    }
}
