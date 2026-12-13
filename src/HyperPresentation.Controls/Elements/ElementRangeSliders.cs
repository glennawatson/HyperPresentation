// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws, drives and names a <see cref="RangeSlider"/>.</summary>
internal static class ElementRangeSliders
{
    /// <summary>Gets whether an element is a range slider, which takes the keyboard and stretches across.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool Owns(IElement element) => element is RangeSlider;

    /// <summary>Measures a range slider.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <returns>The size, or <see langword="null"/> for another kind.</returns>
    internal static ControlSize? Measure(ControlLook look, IElement element) => element is RangeSlider ? RangeSliderPainter.Measure(look) : null;

    /// <summary>Draws a range slider.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was a range slider.</returns>
    internal static bool Draw(IFramePass pass, ControlLook look, IElement element, ControlState state)
    {
        if (element is not RangeSlider range)
        {
            return false;
        }

        RangeSliderPainter.Draw(pass, look, range.Bounds, ContentOf(range), state);
        return true;
    }

    /// <summary>Puts the keyboard on the handle nearer a press and moves it there.</summary>
    /// <param name="look">The look.</param>
    /// <param name="range">The range slider.</param>
    /// <param name="x">The press's x.</param>
    internal static void Press(ControlLook look, RangeSlider range, double x)
    {
        if (!range.IsEnabled)
        {
            return;
        }

        range.IsUpperActive = RangeSliderPainter.NearestHandle(look, range.Bounds, ContentOf(range), x) == RangeSliderPainter.UpperHandle;
        Drag(look, range, x);
    }

    /// <summary>Moves the handle the keyboard is on to the pointer.</summary>
    /// <param name="look">The look.</param>
    /// <param name="range">The range slider.</param>
    /// <param name="x">The pointer's x.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Drag(ControlLook look, RangeSlider range, double x) =>
        range.Change(range.Minimum + (SliderPainter.FractionAt(look, range.Bounds, x) * (range.Maximum - range.Minimum)));

    /// <summary>Lights the handle under the pointer.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The pointer's x.</param>
    /// <returns><see langword="true"/> when the lit handle changed.</returns>
    internal static bool Hover(ControlLook look, IElement element, double x)
    {
        if (element is not RangeSlider range)
        {
            return false;
        }

        var handle = RangeSliderPainter.HandleAt(look, range.Bounds, ContentOf(range), x);
        if (handle == range.HoverHandle)
        {
            return false;
        }

        range.HoverHandle = handle;
        range.Invalidate(false);
        return true;
    }

    /// <summary>Puts out the lit handle once the pointer leaves.</summary>
    /// <param name="element">The element.</param>
    internal static void Leave(IElement element)
    {
        if (element is RangeSlider range)
        {
            range.HoverHandle = RangeSliderPainter.NoHandle;
        }
    }

    /// <summary>Lets a range slider use a key on its active handle: arrows step, page keys step ten times, Home and End go as far as the handle can.</summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(IElement element, Key key)
    {
        if (element is not RangeSlider range)
        {
            return false;
        }

        var value = range.ActiveValue;
        var step = range.Step > 0 ? range.Step : range.PageStep;
        double? moved = key switch
        {
            Core.Input.Key.Right or Core.Input.Key.Up => value + step,
            Core.Input.Key.Left or Core.Input.Key.Down => value - step,
            Core.Input.Key.PageUp => value + range.PageStep,
            Core.Input.Key.PageDown => value - range.PageStep,
            Core.Input.Key.Home => range.Minimum,
            Core.Input.Key.End => range.Maximum,
            _ => null,
        };

        if (moved is not { } chosen)
        {
            return false;
        }

        range.Change(chosen);
        return true;
    }

    /// <summary>Moves the keyboard between a focused range slider's handles with Tab and Shift+Tab before it leaves the control.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the keyboard moved to the other handle.</returns>
    internal static bool Tab(ElementHost host, Key key, KeyModifiers held)
    {
        if (key != Core.Input.Key.Tab || (held & KeyModifiers.Control) != 0 || host.Focused is not RangeSlider range || !ElementInput.IsUsable(range))
        {
            return false;
        }

        var backwards = (held & KeyModifiers.Shift) != 0;
        if (range.IsUpperActive != backwards)
        {
            return false;
        }

        range.IsUpperActive = !backwards;
        host.FocusVisible = true;
        return true;
    }

    /// <summary>Puts the keyboard on the handle at the end focus came in from: the lower going forwards, the upper going back.</summary>
    /// <param name="focused">The control the keyboard moved to.</param>
    /// <param name="backwards">Whether the keyboard moved backwards.</param>
    internal static void Entered(IElement? focused, bool backwards)
    {
        if (focused is RangeSlider range)
        {
            range.IsUpperActive = backwards;
        }
    }

    /// <summary>Gets the role of a range slider: a slider.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/> for another kind.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static AccessibleRole? RoleOf(IElement element) => element is RangeSlider ? AccessibleRole.Slider : null;

    /// <summary>Gets the value a reader follows: the value of the handle the keyboard is on.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/> for another kind.</returns>
    internal static object? ValueOf(IElement element) => element is RangeSlider range ? range.ActiveValue : null;

    /// <summary>Gets what a range slider shows.</summary>
    /// <param name="range">The range slider.</param>
    /// <returns>The content.</returns>
    private static RangeSliderContent ContentOf(RangeSlider range) =>
        new(range.LowerFraction, range.UpperFraction, range.IsUpperActive, range.HoverHandle, range.ShowTicks ? range.Steps : 0);
}
