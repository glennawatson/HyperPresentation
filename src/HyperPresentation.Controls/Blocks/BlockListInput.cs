// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Windows;

namespace HyperPresentation.Controls.Blocks;

/// <summary>Takes a block list's pointer and keys: a click or the arrow keys make a block current, and Enter or a second click chooses it.</summary>
public static class BlockListInput
{
    /// <summary>How far, in pixels, a view can be from where it should go and still count as there.</summary>
    private const double Tolerance = 0.5;

    /// <summary>How soon a second click on a block counts as a double click.</summary>
    private static readonly TimeSpan DoubleClick = TimeSpan.FromMilliseconds(500);

    /// <summary>Handles an event the canvas offers.</summary>
    /// <param name="content">The list.</param>
    /// <param name="windowEvent">The event.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    /// <returns><see langword="true"/> when the list used the event.</returns>
    public static bool Handle(BlockListContent content, in WindowEvent windowEvent, in LayoutRect view)
    {
        ArgumentNullException.ThrowIfNull(content);
        return windowEvent.Kind switch
        {
            WindowEventKind.PointerDown => Press(content, windowEvent, view),
            WindowEventKind.PointerUp => Release(content),
            WindowEventKind.KeyDown => Keyed(content, windowEvent),
            _ => false,
        };
    }

    /// <summary>Makes a block current as the user would, and signals.</summary>
    /// <param name="content">The list.</param>
    /// <param name="index">The block.</param>
    public static void Move(BlockListContent content, int index)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (index < 0 || index >= content.Store.Count)
        {
            return;
        }

        SetCurrent(content, index);
        BlockListScroll.Reveal(content, index);
    }

    /// <summary>Makes a block current, or none with -1, and signals when it changed.</summary>
    /// <param name="content">The list.</param>
    /// <param name="index">The block.</param>
    public static void SetCurrent(BlockListContent content, int index)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (content.Current == index)
        {
            return;
        }

        content.Current = index;
        content.Version++;
        content.Pane.Redraw();
        content.CurrentChanged.OnNext(index);
    }

    /// <summary>Signals a block as chosen.</summary>
    /// <param name="content">The list.</param>
    /// <param name="index">The block.</param>
    public static void Choose(BlockListContent content, int index)
    {
        ArgumentNullException.ThrowIfNull(content);
        if (index >= 0 && index < content.Store.Count)
        {
            content.Chosen.OnNext(index);
        }
    }

    /// <summary>Finds the block at a point.</summary>
    /// <param name="content">The list.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    /// <param name="y">Down the window.</param>
    /// <returns>The block's number, or -1 past the last.</returns>
    public static int BlockAt(BlockListContent content, in LayoutRect view, double y)
    {
        ArgumentNullException.ThrowIfNull(content);
        var distance = content.Pane.Scroll.Y + y - view.Y;
        return distance >= content.Flow.Total ? -1 : content.Flow.IndexAt(distance);
    }

    /// <summary>Takes a press inside the view: it makes the block under it current, and a second one soon after chooses it.</summary>
    /// <param name="content">The list.</param>
    /// <param name="windowEvent">The press.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    /// <returns><see langword="true"/> when the press was a left press in the view.</returns>
    private static bool Press(BlockListContent content, in WindowEvent windowEvent, in LayoutRect view)
    {
        if ((windowEvent.Buttons & PointerButtons.Left) == 0 || !view.Contains(windowEvent.X, windowEvent.Y))
        {
            return false;
        }

        content.Pressed = true;
        var index = BlockAt(content, view, windowEvent.Y);
        if (index >= 0)
        {
            Click(content, index);
        }

        return true;
    }

    /// <summary>Takes a click on a block.</summary>
    /// <param name="content">The list.</param>
    /// <param name="index">The block.</param>
    private static void Click(BlockListContent content, int index)
    {
        var time = ElementChanges.Owner(content.Pane)?.Time ?? TimeProvider.System;
        var now = time.GetTimestamp();
        var twice = index == content.ClickedBlock && time.GetElapsedTime(content.ClickedAt, now) <= DoubleClick;
        SetCurrent(content, index);
        content.ClickedBlock = twice ? -1 : index;
        content.ClickedAt = now;
        if (twice)
        {
            Choose(content, index);
        }
    }

    /// <summary>Takes the end of a press this list took.</summary>
    /// <param name="content">The list.</param>
    /// <returns><see langword="true"/> when a press was held.</returns>
    private static bool Release(BlockListContent content)
    {
        var held = content.Pressed;
        content.Pressed = false;
        return held;
    }

    /// <summary>Takes a key press: the movement keys with nothing held, and Shift with Space to go back a screenful.</summary>
    /// <param name="content">The list.</param>
    /// <param name="windowEvent">The key press.</param>
    /// <returns><see langword="true"/> when the list used the key.</returns>
    private static bool Keyed(BlockListContent content, in WindowEvent windowEvent) => windowEvent.Held switch
    {
        KeyModifiers.None => Navigate(content, windowEvent.Key),
        KeyModifiers.Shift => windowEvent.Key == Key.Space && ScreenScroll(content, -1),
        _ => false,
    };

    /// <summary>Scrolls the view by one screenful, as reading screen by screen does, and makes the block at the top of the view current.</summary>
    /// <param name="content">The list.</param>
    /// <param name="direction">1 to go on, -1 to go back.</param>
    /// <returns><see langword="true"/>, because the list takes the key whether or not the view could move.</returns>
    private static bool ScreenScroll(BlockListContent content, int direction)
    {
        if (content.Store.Count == 0)
        {
            return true;
        }

        var scroll = content.Pane.Scroll;
        var farthest = Math.Max(0, scroll.Extent.Height - scroll.Viewport.Height);
        var target = Math.Clamp(scroll.Y + (direction * scroll.Viewport.Height), 0, farthest);

        // A view that cannot move any more goes to the last or the first block instead.
        if (Math.Abs(target - scroll.Y) <= Tolerance)
        {
            Move(content, direction > 0 ? content.Store.Count - 1 : 0);
            return true;
        }

        BlockListScroll.ScrollByScreens(content, direction);
        SetCurrent(content, Math.Max(0, content.Flow.IndexAt(target)));
        return true;
    }

    /// <summary>Takes a key that moves the current block or the view, or chooses a block.</summary>
    /// <param name="content">The list.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was one of those.</returns>
    private static bool Navigate(BlockListContent content, Key key)
    {
        var count = content.Store.Count;
        switch (key)
        {
            case Key.Up:
            {
                Step(content, -1);
                return true;
            }

            case Key.Down:
            {
                Step(content, 1);
                return true;
            }

            case Key.PageUp:
            {
                return ScreenScroll(content, -1);
            }

            case Key.PageDown or Key.Space:
            {
                return ScreenScroll(content, 1);
            }

            case Key.Home:
            {
                Move(content, 0);
                return true;
            }

            case Key.End:
            {
                Move(content, count - 1);
                return true;
            }

            case Key.Enter:
            {
                Choose(content, content.Current);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Moves the current block by a number of blocks, from the first on the screen when there is none.</summary>
    /// <param name="content">The list.</param>
    /// <param name="by">How many blocks, negative to go back.</param>
    private static void Step(BlockListContent content, int by)
    {
        if (content.Store.Count == 0)
        {
            return;
        }

        // With no current block, the first step lands on the block at the top of the view.
        var start = content.Current;
        if (start < 0)
        {
            start = content.Anchor + (by > 0 ? -1 : 1);
        }

        Move(content, Math.Clamp(start + by, 0, content.Store.Count - 1));
    }
}
