// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Painting;

/// <summary>Draws a range slider as a level slider is drawn, with the accent filling the groove between two round handles.</summary>
public static class RangeSliderPainter
{
    /// <summary>The handle number of the lower handle.</summary>
    internal const int LowerHandle = 0;

    /// <summary>The handle number of the upper handle.</summary>
    internal const int UpperHandle = 1;

    /// <summary>The handle number for neither handle.</summary>
    internal const int NoHandle = -1;

    /// <summary>The states a handle takes only when it is the one hovered or the one the keyboard is on.</summary>
    private const ControlState HandleStates = ControlState.Hovered | ControlState.Pressed | ControlState.Focused | ControlState.Checked;

    /// <summary>Measures a range slider: the size of a level slider.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ControlSize Measure(ControlLook look) => SliderPainter.Measure(look);

    /// <summary>Gets the handle a press moves: the nearer one, or where both sit together, the one on the side pressed.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="x">The press's x.</param>
    /// <returns>0 for the lower handle, 1 for the upper.</returns>
    public static int NearestHandle(ControlLook look, in LayoutRect bounds, in RangeSliderContent content, double x)
    {
        var lower = Centre(look, bounds, content.Lower);
        var upper = Centre(look, bounds, content.Upper);
        var toLower = Math.Abs(x - lower);
        var toUpper = Math.Abs(x - upper);
        if (toUpper < toLower)
        {
            return UpperHandle;
        }

        return toLower < toUpper || x <= upper ? LowerHandle : UpperHandle;
    }

    /// <summary>Gets the handle under a point; where both sit together, the one the keyboard is on.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="x">The point's x.</param>
    /// <returns>0 for the lower handle, 1 for the upper, -1 for neither.</returns>
    public static int HandleAt(ControlLook look, in LayoutRect bounds, in RangeSliderContent content, double x)
    {
        var lower = OnHandle(look, bounds, content.Lower, x);
        var upper = OnHandle(look, bounds, content.Upper, x);
        if (upper && (!lower || content.IsUpperActive))
        {
            return UpperHandle;
        }

        return lower ? LowerHandle : NoHandle;
    }

    /// <summary>Draws a range slider: the groove, the accent between the handles, ticks when asked, and both handles.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="state">The slider's state; hover and press go only to the handle they belong to, and the keyboard's mark to the active handle.</param>
    public static void Draw(IFramePass pass, ControlLook look, in LayoutRect bounds, in RangeSliderContent content, ControlState state)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(look);
        if (content.Steps is > 0 and <= SliderPainter.MostTicks)
        {
            SliderPainter.DrawTicks(pass, look, bounds, false, content.Steps);
        }

        var thickness = look.Metrics.GrooveThickness;
        var groove = new LayoutRect(bounds.X, Math.Round(bounds.Y + ((bounds.Height - thickness) * Ink.Half)), bounds.Width, thickness);
        var window = look.Palette.Window;
        var accent = Shades.Has(state, ControlState.Disabled) ? Shades.Fade(look.Palette.Accent, window.Background) : look.Palette.Accent;
        ShapePainter.Fill(pass, look.Shapes, groove, thickness >> 1, Shades.Groove(window));
        var from = Centre(look, bounds, content.Lower);
        ShapePainter.Fill(pass, look.Shapes, groove with { X = from, Width = Math.Max(0, Centre(look, bounds, content.Upper) - from) }, thickness >> 1, accent);

        // The active handle is drawn last so it sits on top where the two meet.
        var active = content.IsUpperActive ? UpperHandle : LowerHandle;
        DrawHandle(pass, look, bounds, content, 1 - active, state);
        DrawHandle(pass, look, bounds, content, active, state);
    }

    /// <summary>Draws one handle with the states that belong to it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="content">What it shows.</param>
    /// <param name="handle">The handle.</param>
    /// <param name="state">The slider's state.</param>
    private static void DrawHandle(IFramePass pass, ControlLook look, in LayoutRect bounds, in RangeSliderContent content, int handle, ControlState state)
    {
        var active = handle == (content.IsUpperActive ? UpperHandle : LowerHandle);
        var own = (state & ~HandleStates)
            | (handle == content.Hover ? state & ControlState.Hovered : ControlState.None)
            | (active ? state & (ControlState.Pressed | ControlState.Focused) : ControlState.None);
        var box = SliderPainter.HandleBounds(look, bounds, handle == UpperHandle ? content.Upper : content.Lower);
        var colors = Shades.Button(look, own);
        ShapePainter.Box(pass, look.Shapes, box, look.Metrics.HandleSize >> 1, colors.Fill, colors.Outline, colors.Line);
    }

    /// <summary>Gets whether a point's x is on the handle at a share of the range.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="fraction">The handle's share of the range.</param>
    /// <param name="x">The point's x.</param>
    /// <returns><see langword="true"/> when it is on the handle.</returns>
    private static bool OnHandle(ControlLook look, in LayoutRect bounds, double fraction, double x)
    {
        var box = SliderPainter.HandleBounds(look, bounds, fraction);
        return x >= box.X && x < box.Right;
    }

    /// <summary>Gets the x of a handle's centre.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The slider.</param>
    /// <param name="fraction">The handle's share of the range.</param>
    /// <returns>The x.</returns>
    private static double Centre(ControlLook look, in LayoutRect bounds, double fraction)
    {
        var box = SliderPainter.HandleBounds(look, bounds, fraction);
        return box.X + (box.Width * Ink.Half);
    }
}
