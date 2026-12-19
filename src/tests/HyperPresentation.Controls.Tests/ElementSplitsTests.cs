// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks which pane of a split view takes the change when its room changes.</summary>
public sealed class ElementSplitsTests
{
    /// <summary>The width of the window at first.</summary>
    private const int Width = 800;

    /// <summary>The width of a wider window.</summary>
    private const int Wide = 1200;

    /// <summary>The width of a window with too little room.</summary>
    private const int Narrow = 200;

    /// <summary>The height of the window.</summary>
    private const int Height = 300;

    /// <summary>Where the divider starts.</summary>
    private const double Quarter = 0.25;

    /// <summary>Verifies the fixed pane keeps its width as the window grows, gives way while there is no room and takes its width back after.</summary>
    /// <param name="pane">The fixed pane.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SplitPane.First)]
    [Arguments(SplitPane.Second)]
    public async Task FixedPane_KeepsItsWidth(SplitPane pane)
    {
        using var split = Split(pane);
        using var driver = new ElementDriver(split, Width, Height);
        var moves = 0;
        using var watch = split.PositionChanged.SubscribeSafe(_ => moves++);
        var kept = split.Children[(int)pane - 1];
        var first = kept.Bounds.Width;
        var start = split.Position;
        driver.Resize(Wide, Height);
        driver.Layout();
        var wide = kept.Bounds.Width;
        var moved = split.Position;
        driver.Resize(Narrow, Height);
        driver.Layout();
        var narrow = kept.Bounds.Width;
        driver.Resize(Width, Height);
        driver.Layout();

        await Assert.That(wide).IsEqualTo(first);
        await Assert.That(moved).IsNotEqualTo(start);
        await Assert.That(narrow).IsLessThanOrEqualTo(Narrow);
        await Assert.That(kept.Bounds.Width).IsEqualTo(first);
        await Assert.That(moves).IsEqualTo(0);
    }

    /// <summary>Verifies the size the person drags the pane to is the one it keeps.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DraggedPane_KeepsTheNewWidth()
    {
        using var split = Split(SplitPane.First);
        using var driver = new ElementDriver(split, Width, Height);
        driver.Resize(Wide, Height);
        driver.Layout();
        _ = driver.Down(split.Divider.X + 1, split.Divider.Y + 1);
        _ = driver.Move(split.Divider.X + Narrow, split.Divider.Y + 1);
        _ = driver.Up(split.Divider.X + Narrow, split.Divider.Y + 1);
        driver.Layout();
        var dragged = split.Children[0].Bounds.Width;
        driver.Resize(Width, Height);
        driver.Layout();

        await Assert.That(dragged).IsGreaterThan(Width * Quarter);
        await Assert.That(Math.Abs(split.Children[0].Bounds.Width - dragged)).IsLessThanOrEqualTo(1);
    }

    /// <summary>Verifies both panes keep their share when neither is fixed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NoFixedPane_KeepsTheShare()
    {
        using var split = Split(SplitPane.None);
        using var driver = new ElementDriver(split, Width, Height);
        var first = split.Children[0].Bounds.Width;
        driver.Resize(Wide, Height);
        driver.Layout();

        await Assert.That(split.Children[0].Bounds.Width).IsGreaterThan(first);
        await Assert.That(split.Position).IsEqualTo(Quarter);
    }

    /// <summary>Makes a split view of two labels.</summary>
    /// <param name="pane">The fixed pane.</param>
    /// <returns>The split view.</returns>
    private static SplitView Split(SplitPane pane)
    {
        var split = new SplitView { Position = Quarter, FixedPane = pane };
        split.Add(new Label { Text = "a" });
        split.Add(new Label { Text = "b" });
        return split;
    }
}
