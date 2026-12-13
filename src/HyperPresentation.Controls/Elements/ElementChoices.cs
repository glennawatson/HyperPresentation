// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws, drives and names the step choosers: <see cref="Rating"/>, <see cref="ItemSpinner"/>, <see cref="Pager"/> and <see cref="ScrollBar"/>.</summary>
internal static class ElementChoices
{
    /// <summary>Gets whether an element is one kept here, all of which take the keyboard.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    internal static bool Owns(IElement element) => element is Rating or ItemSpinner or Pager or ScrollBar;

    /// <summary>Measures a control kept here.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for another kind.</returns>
    internal static ControlSize? Measure(ControlLook look, IElement element) => element switch
    {
        Rating rating => ChoicePainter.MeasureRating(look, rating.Maximum),
        ItemSpinner spinner => ChoicePainter.MeasureSpinner(look, spinner.Columns),
        Pager pager => ChoicePainter.MeasurePager(look, pager.PageCount),
        ScrollBar { IsVertical: true } => new ControlSize(look.Metrics.ScrollBarWidth, look.Metrics.ButtonMinWidth),
        ScrollBar => new ControlSize(look.Metrics.ButtonMinWidth, look.Metrics.ScrollBarWidth),
        _ => null,
    };

    /// <summary>Gets whether a control kept here stretches across a column: a bar that runs across does.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    internal static bool Stretches(IElement element) => element is ScrollBar { IsVertical: false };

    /// <summary>Draws a control kept here.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was one.</returns>
    internal static bool Draw(IFramePass pass, ControlLook look, IElement element, ControlState state)
    {
        var bounds = element.Bounds;
        switch (element)
        {
            case Rating rating:
            {
                ChoicePainter.Rating(pass, look, bounds, rating.Value, rating.Maximum, rating.IsReadOnly ? 0 : rating.HoverStar, state);
                return true;
            }

            case ItemSpinner spinner:
            {
                ChoicePainter.Spinner(pass, look, bounds, spinner.SelectedItem, state);
                return true;
            }

            case Pager pager:
            {
                ChoicePainter.Pager(pass, look, bounds, new(pager.Page, pager.PageCount, pager.HoverSlot, pager.PageTexts), state);
                return true;
            }

            case ScrollBar bar:
            {
                ScrollPainter.Draw(pass, look, BarOf(look, bar), bar.StartShare, bar.LengthShare, state, bar.IsVertical);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Acts on a press on a scroll bar: takes the thumb, or moves a page towards the press.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="x">The press's x.</param>
    /// <param name="y">The press's y.</param>
    internal static void Press(ControlLook look, ScrollBar bar, double x, double y)
    {
        var thumb = ScrollPainter.ThumbBounds(look, BarOf(look, bar), bar.StartShare, bar.LengthShare, bar.IsVertical);
        var along = bar.IsVertical ? y : x;
        var start = bar.IsVertical ? thumb.Y : thumb.X;
        var end = bar.IsVertical ? thumb.Bottom : thumb.Right;
        if (along >= start && along < end)
        {
            bar.Grip = along - start;
            return;
        }

        bar.Grip = double.NaN;
        bar.Change(bar.Value + (along < start ? -bar.PageStep : bar.PageStep));
    }

    /// <summary>Moves a scroll bar's thumb with the pointer that took it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bar">The bar.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the bar's thumb is held.</returns>
    internal static bool Drag(ControlLook look, ScrollBar bar, double x, double y)
    {
        if (double.IsNaN(bar.Grip))
        {
            return false;
        }

        var bounds = BarOf(look, bar);
        var thumb = ScrollPainter.ThumbBounds(look, bounds, bar.StartShare, bar.LengthShare, bar.IsVertical);
        var travel = bar.IsVertical ? bounds.Height - thumb.Height : bounds.Width - thumb.Width;
        var moved = (bar.IsVertical ? y - bounds.Y : x - bounds.X) - bar.Grip;
        bar.Change(travel > 0 ? moved / travel * bar.Most : 0);
        return true;
    }

    /// <summary>Does what a click on a control kept here does.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">Where the click came up, across.</param>
    /// <param name="y">Where the click came up, down.</param>
    /// <returns><see langword="true"/> when it was one.</returns>
    internal static bool Click(ControlLook look, IElement element, double x, double y)
    {
        switch (element)
        {
            case Rating rating:
            {
                rating.Choose(ChoicePainter.StarAt(look, rating.Bounds, rating.Maximum, x));
                return true;
            }

            case ItemSpinner spinner:
            {
                spinner.Step(-StepperPainter.DirectionAt(look, spinner.Bounds, x, y));
                return true;
            }

            case Pager pager:
            {
                ClickPager(look, pager, x);
                return true;
            }

            default:
            {
                // A scroll bar acts on the press, and other kinds are not kept here.
                return element is ScrollBar;
            }
        }
    }

    /// <summary>Lets a control kept here use a key.</summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(IElement element, Key key) => element switch
    {
        Rating rating => RatingKey(rating, key),
        ItemSpinner spinner => SpinnerKey(spinner, key),
        Pager pager => PagerKey(pager, key),
        ScrollBar bar => ScrollKey(bar, key),
        _ => false,
    };

    /// <summary>Lets an item spinner take a typed letter: it goes to the next item that starts with it.</summary>
    /// <param name="element">The element the keyboard is on.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when an item starts with it.</returns>
    internal static bool Type(IElement element, System.Text.Rune character)
    {
        if (element is not ItemSpinner spinner || spinner.Items.Count == 0)
        {
            return false;
        }

        Span<char> typed = stackalloc char[2];
        var length = character.EncodeToUtf16(typed);
        var count = spinner.Items.Count;
        for (var i = 1; i <= count; i++)
        {
            var index = (Math.Max(spinner.SelectedIndex, 0) + i) % count;
            if (!spinner.Items[index].AsSpan().StartsWith(typed[..length], StringComparison.CurrentCultureIgnoreCase))
            {
                continue;
            }

            spinner.Choose(index);
            return true;
        }

        return false;
    }

    /// <summary>Lights the part of a control kept here under the pointer.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The pointer's x.</param>
    /// <returns><see langword="true"/> when the lit part changed.</returns>
    internal static bool Hover(ControlLook look, IElement element, double x)
    {
        switch (element)
        {
            case Rating { IsReadOnly: false } rating:
            {
                var star = ChoicePainter.StarAt(look, rating.Bounds, rating.Maximum, x);
                if (star == rating.HoverStar)
                {
                    return false;
                }

                rating.HoverStar = star;
                rating.Invalidate(false);
                return true;
            }

            case Pager pager:
            {
                Span<int> slots = stackalloc int[PagerSlots.Most];
                var slot = ChoicePainter.SlotAt(look, pager.Bounds, pager.PageCount, PagerSlots.Fill(pager.Page, pager.PageCount, slots), x);
                if (slot == pager.HoverSlot)
                {
                    return false;
                }

                pager.HoverSlot = slot;
                pager.Invalidate(false);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Puts out the lit part of a control kept here the pointer left.</summary>
    /// <param name="element">The element.</param>
    internal static void Leave(IElement element)
    {
        if (element is Rating rating)
        {
            rating.HoverStar = 0;
        }
        else if (element is Pager pager)
        {
            pager.HoverSlot = -1;
        }
    }

    /// <summary>Gets the role of a control kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/>.</returns>
    internal static AccessibleRole? RoleOf(IElement element) => element switch
    {
        Rating => AccessibleRole.Slider,
        ItemSpinner or Pager => AccessibleRole.SpinButton,
        ScrollBar => AccessibleRole.ScrollBar,
        _ => null,
    };

    /// <summary>Gets the name a reader speaks for a control kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/>.</returns>
    internal static string? NameOf(IElement element) => element switch
    {
        Rating rating => rating.Text,
        ItemSpinner spinner => spinner.Text,
        Pager pager => pager.Text,
        _ => null,
    };

    /// <summary>Gets the value a reader follows for a control kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/>.</returns>
    internal static object? ValueOf(IElement element) => element switch
    {
        Rating rating => rating.Value,
        ItemSpinner spinner => spinner.SelectedItem,
        Pager pager => pager.Page,
        ScrollBar bar => bar.Value,
        _ => null,
    };

    /// <summary>Gets the states of a control kept here.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The states.</returns>
    internal static AccessibleStates StatesOf(IElement element) => element switch
    {
        Rating { IsReadOnly: true } => AccessibleStates.Horizontal | AccessibleStates.ReadOnly,
        Rating or Pager or ScrollBar { IsVertical: false } => AccessibleStates.Horizontal,
        ScrollBar => AccessibleStates.Vertical,
        _ => AccessibleStates.None,
    };

    /// <summary>
    /// Gets the bar a scroll bar draws and takes the pointer in: the look's scroll bar width thick, centred across the element, so a
    /// tall or wide element never makes the bar's rounded ends any larger.
    /// </summary>
    /// <param name="look">The look.</param>
    /// <param name="bar">The scroll bar.</param>
    /// <returns>The bar.</returns>
    internal static Core.Layout.LayoutRect BarOf(ControlLook look, ScrollBar bar)
    {
        var bounds = bar.Bounds;
        var thick = look.Metrics.ScrollBarWidth;
        return bar.IsVertical
            ? new(Math.Round(bounds.X + ((bounds.Width - thick) * Painting.Ink.Half)), bounds.Y, Math.Min(thick, bounds.Width), bounds.Height)
            : new(bounds.X, Math.Round(bounds.Y + ((bounds.Height - thick) * Painting.Ink.Half)), bounds.Width, Math.Min(thick, bounds.Height));
    }

    /// <summary>Goes to the page, or the page before or after, under a click on a pager.</summary>
    /// <param name="look">The look.</param>
    /// <param name="pager">The pager.</param>
    /// <param name="x">Where the click came up, across.</param>
    private static void ClickPager(ControlLook look, Pager pager, double x)
    {
        Span<int> slots = stackalloc int[PagerSlots.Most];
        var shown = PagerSlots.Fill(pager.Page, pager.PageCount, slots);
        var slot = ChoicePainter.SlotAt(look, pager.Bounds, pager.PageCount, shown, x);
        var value = slot < 0 ? PagerSlots.Gap : slots[slot];
        if (value == PagerSlots.Gap)
        {
            return;
        }

        pager.GoTo(value switch
        {
            PagerSlots.Previous => pager.Page - 1,
            PagerSlots.Next => pager.Page + 1,
            _ => value,
        });
    }

    /// <summary>Handles a key on a rating: the arrows give or take a star, Home clears it and End gives every star.</summary>
    /// <param name="rating">The rating.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool RatingKey(Rating rating, Key key)
    {
        int? stars = key switch
        {
            Core.Input.Key.Right or Core.Input.Key.Up => rating.Value + 1,
            Core.Input.Key.Left or Core.Input.Key.Down => rating.Value - 1,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => rating.Maximum,
            _ => null,
        };
        if (stars is not { } chosen)
        {
            return false;
        }

        rating.Change(chosen);
        return true;
    }

    /// <summary>Handles a key on an item spinner: Up and Down step, Home and End go to the ends.</summary>
    /// <param name="spinner">The spinner.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool SpinnerKey(ItemSpinner spinner, Key key)
    {
        switch (key)
        {
            case Core.Input.Key.Up or Core.Input.Key.Down:
            {
                spinner.Step(key == Core.Input.Key.Up ? -1 : 1);
                return true;
            }

            case Core.Input.Key.Home or Core.Input.Key.End:
            {
                spinner.Choose(key == Core.Input.Key.Home ? 0 : spinner.Items.Count - 1);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Handles a key on a pager: Left and Right go a page, Home and End to the first and last.</summary>
    /// <param name="pager">The pager.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool PagerKey(Pager pager, Key key)
    {
        int? page = key switch
        {
            Core.Input.Key.Right or Core.Input.Key.PageDown => pager.Page + 1,
            Core.Input.Key.Left or Core.Input.Key.PageUp => pager.Page - 1,
            Core.Input.Key.Home => 1,
            Core.Input.Key.End => pager.PageCount,
            _ => null,
        };
        if (page is not { } chosen)
        {
            return false;
        }

        pager.GoTo(chosen);
        return true;
    }

    /// <summary>Handles a key on a scroll bar: the arrows move a step, the page keys a page, Home and End to the ends.</summary>
    /// <param name="bar">The bar.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool ScrollKey(ScrollBar bar, Key key)
    {
        double? value = key switch
        {
            Core.Input.Key.Down or Core.Input.Key.Right => bar.Value + bar.Step,
            Core.Input.Key.Up or Core.Input.Key.Left => bar.Value - bar.Step,
            Core.Input.Key.PageDown => bar.Value + bar.PageStep,
            Core.Input.Key.PageUp => bar.Value - bar.PageStep,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => bar.Most,
            _ => null,
        };
        if (value is not { } chosen)
        {
            return false;
        }

        bar.Change(chosen);
        return true;
    }
}
