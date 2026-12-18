// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a block list's keys and clicks: moving the current block, choosing it with Enter or a double click, and ignoring what it does not take.</summary>
public sealed class BlockListInputTests
{
    /// <summary>The blocks of a long list.</summary>
    private const int Long = 100;

    /// <summary>The blocks in a group.</summary>
    private const int Group = 10;

    /// <summary>The blocks of a short list, which leaves room below the last.</summary>
    private const int Short = 2;

    /// <summary>The milliseconds past a double click's time.</summary>
    private const int Slow = 700;

    /// <summary>Checks the arrow keys, Page keys, Home and End move the current block and keep it in view, and each move is signalled.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_MoveTheCurrentBlockAndKeepItInView()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var moves = new List<int>();
        using var watch = fixture.List.CurrentChanged.SubscribeSafe(moves.Add);
        fixture.Driver.Host.Focus(fixture.Pane);

        var down = fixture.Driver.Key(Key.Down);
        var again = fixture.Driver.Key(Key.Down);
        var up = fixture.Driver.Key(Key.Up);
        var pageDown = fixture.Driver.Key(Key.PageDown);
        fixture.Settle();
        var afterPage = fixture.List.Current;
        var pageUp = fixture.Driver.Key(Key.PageUp);
        var end = fixture.Driver.Key(Key.End);
        fixture.Settle();
        var last = fixture.List.Current;
        var lastShown = fixture.Content.LastShown;
        var home = fixture.Driver.Key(Key.Home);
        fixture.Settle();

        await Assert.That(down && again && up && pageDown && pageUp && end && home).IsTrue();
        await Assert.That(afterPage).IsGreaterThan(1);
        await Assert.That(last).IsEqualTo(Long - 1);
        await Assert.That(lastShown).IsEqualTo(Long - 1);
        await Assert.That(fixture.List.Current).IsEqualTo(0);
        await Assert.That(fixture.List.FirstVisible).IsEqualTo(0);
        await Assert.That(moves[0]).IsEqualTo(0);
        await Assert.That(moves.Count).IsGreaterThan(1 + 1 + 1);
    }

    /// <summary>Checks the first arrow key with no current block lands on the block at the top of the view, going either way.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_StartFromTheTopOfTheView()
    {
        using var fixture = new BlockListFixture(Long, Group);
        fixture.List.FirstVisible = Group;
        fixture.Settle();
        fixture.Driver.Host.Focus(fixture.Pane);

        _ = fixture.Driver.Key(Key.Down);
        var next = fixture.List.Current;
        fixture.List.Current = -1;
        _ = fixture.Driver.Key(Key.Up);

        await Assert.That(next).IsEqualTo(Group);
        await Assert.That(fixture.List.Current).IsEqualTo(Group);
    }

    /// <summary>Checks Enter chooses the current block, signalling it, and does nothing with none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Enter_ChoosesTheCurrentBlock()
    {
        using var fixture = new BlockListFixture(Long, Group);
        var chosen = new List<int>();
        using var watch = fixture.List.Chosen.SubscribeSafe(chosen.Add);
        fixture.Driver.Host.Focus(fixture.Pane);

        var none = fixture.Driver.Key(Key.Enter);
        _ = fixture.Driver.Key(Key.Down);
        var one = fixture.Driver.Key(Key.Enter);

        await Assert.That(none && one).IsTrue();
        await Assert.That(chosen.Count).IsEqualTo(1);
        await Assert.That(chosen[0]).IsEqualTo(0);
    }

    /// <summary>Checks keys with a modifier held, and other keys, are left to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_LeaveWhatTheyDoNotTake()
    {
        using var fixture = new BlockListFixture(Long, Group);
        fixture.Driver.Host.Focus(fixture.Pane);

        var control = fixture.Driver.Key(Key.Down, KeyModifiers.Control);
        var letter = fixture.Driver.Key(Key.A);
        var released = fixture.Driver.Send(WindowEventKind.KeyUp, 0, 0, (uint)Key.Down, KeyModifiers.None);

        await Assert.That(control).IsFalse();
        await Assert.That(letter).IsFalse();
        await Assert.That(released).IsFalse();
        await Assert.That(fixture.List.Current).IsEqualTo(-1);
    }

    /// <summary>Checks a list with no blocks takes the movement keys and does nothing with them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Keys_DoNothingWithNoBlocks()
    {
        using var fixture = new BlockListFixture(0, Group);
        var chosen = new List<int>();
        using var watch = fixture.List.Chosen.SubscribeSafe(chosen.Add);
        fixture.Driver.Host.Focus(fixture.Pane);

        _ = fixture.Driver.Key(Key.Down);
        _ = fixture.Driver.Key(Key.Home);
        _ = fixture.Driver.Key(Key.End);
        _ = fixture.Driver.Key(Key.Enter);
        _ = fixture.Driver.Down(fixture.View.X + 1, fixture.View.Y + 1);
        _ = fixture.Driver.Up(fixture.View.X + 1, fixture.View.Y + 1);

        await Assert.That(fixture.List.Current).IsEqualTo(-1);
        await Assert.That(chosen).IsEmpty();
    }

    /// <summary>Checks a click makes a block current and gives the list the keyboard, a second click soon after chooses it, and a third is a new click.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_MakesCurrentAndTwiceChooses()
    {
        var clock = new HandClock();
        using var fixture = new BlockListFixture(Long, Group);
        fixture.Driver.Host.Time = clock;
        var moves = new List<int>();
        var chosen = new List<int>();
        using var watch = fixture.List.CurrentChanged.SubscribeSafe(moves.Add);
        using var choice = fixture.List.Chosen.SubscribeSafe(chosen.Add);

        fixture.ClickBlock(1);
        var single = chosen.Count;
        fixture.ClickBlock(1);
        var twice = chosen.Count;
        fixture.ClickBlock(1);
        var third = chosen.Count;
        clock.Advance(TimeSpan.FromMilliseconds(Slow));
        fixture.ClickBlock(1 + 1);
        fixture.ClickBlock(1 + 1);
        clock.Advance(TimeSpan.FromMilliseconds(Slow));
        fixture.ClickBlock(1 + 1);

        await Assert.That(single).IsEqualTo(0);
        await Assert.That(twice).IsEqualTo(1);
        await Assert.That(third).IsEqualTo(1);
        await Assert.That(chosen.Count).IsEqualTo(1 + 1);
        await Assert.That(moves).IsEquivalentTo(new[] { 1, 1 + 1 });
        await Assert.That(fixture.Driver.Host.Focused).IsSameReferenceAs(fixture.Pane);
    }

    /// <summary>Checks a click below the last block takes the press and changes nothing, and a right click is left to the window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_BelowTheBlocksAndRightClick()
    {
        using var fixture = new BlockListFixture(Short, Group);
        var below = fixture.BoxOf(Short - 1);
        var bottom = below.Bottom + 1;

        var empty = fixture.Driver.Down(below.X + 1, bottom);
        _ = fixture.Driver.Up(below.X + 1, bottom);
        var right = fixture.Driver.Send(WindowEventKind.PointerDown, (int)below.X + 1, (int)below.Y + 1, (uint)PointerButtons.Right, KeyModifiers.None);

        await Assert.That(empty).IsTrue();
        await Assert.That(right).IsFalse();
        await Assert.That(fixture.List.Current).IsEqualTo(-1);
    }

    /// <summary>Checks a list that is in no window still takes a click, timing it by the system clock.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Click_InAListOutsideAWindowUsesTheSystemClock()
    {
        using var list = new BlockList { Source = BlockSamples.Source(Group, Group) };
        var pane = (Canvas)list.Children[0];
        var content = (BlockListContent)pane.Content!;
        var view = new LayoutRect(0, 0, BlockListFixture.Width, BlockListFixture.Height);
        var press = new WindowEvent(WindowEventKind.PointerDown, 1, 1, (uint)PointerButtons.Left, 0);
        using var frame = new CpuFrame(1, 1);
        _ = content.Flow.Rebuild(TestLook.For(frame.Shapes), TextTypography.Default);

        var taken = content.Handle(press, view);
        _ = content.Handle(press, view);

        await Assert.That(taken).IsTrue();
        await Assert.That(list.Current).IsEqualTo(0);
    }

    /// <summary>Checks a disabled list takes no clicks and no keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Disabled_TakesNothing()
    {
        using var fixture = new BlockListFixture(Long, Group);
        fixture.Driver.Host.Focus(fixture.Pane);
        fixture.List.IsEnabled = false;

        fixture.ClickBlock(1);
        var key = fixture.Driver.Key(Key.Down);

        await Assert.That(key).IsFalse();
        await Assert.That(fixture.List.Current).IsEqualTo(-1);
    }
}
