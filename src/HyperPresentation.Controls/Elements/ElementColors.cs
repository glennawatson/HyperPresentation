// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and drives colour pickers.</summary>
internal static class ElementColors
{
    /// <summary>The bits that hold a colour's red, green and blue.</summary>
    private const uint ColorBits = 0x00FFFFFF;

    /// <summary>Measures a colour picker.</summary>
    /// <param name="look">The look.</param>
    /// <param name="picker">The picker.</param>
    /// <returns>The size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static ControlSize Measure(ControlLook look, ColorPicker picker) => SwatchPainter.Measure(look, picker.Colors.Count, picker.Columns);

    /// <summary>Draws a colour picker's swatches.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="state">Its state.</param>
    internal static void Draw(IFramePass pass, ElementHost host, ColorPicker picker, ControlState state)
    {
        var look = host.Look;
        var chosen = picker.SelectedIndex;
        var focused = Shades.Has(state, ControlState.Focused);
        for (var i = 0; i < picker.Colors.Count; i++)
        {
            var swatch = i == chosen ? ControlState.Checked : ControlState.None;
            swatch |= i == picker.HoverSwatch ? ControlState.Hovered : ControlState.None;
            swatch |= focused && (i == chosen || (chosen < 0 && i == 0)) ? ControlState.Focused : ControlState.None;
            SwatchPainter.Draw(pass, look, SwatchPainter.Bounds(look, picker.Bounds, i, picker.Columns), picker.Colors[i], swatch);
        }
    }

    /// <summary>Chooses the swatch under a click.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="x">The click's x.</param>
    /// <param name="y">The click's y.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static void Click(ElementHost host, ColorPicker picker, double x, double y) =>
        picker.Choose(SwatchPainter.At(host.Look, picker.Bounds, picker.Colors.Count, picker.Columns, x, y));

    /// <summary>Lets a colour picker use a key: Left and Right choose the next swatch, Up and Down the one a row away, Home and End the ends.</summary>
    /// <param name="picker">The picker.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(ColorPicker picker, Key key)
    {
        var current = picker.SelectedIndex;
        var to = key switch
        {
            Core.Input.Key.Left => current - 1,
            Core.Input.Key.Right => current + 1,
            Core.Input.Key.Up => current - picker.Columns,
            Core.Input.Key.Down => current + picker.Columns,
            Core.Input.Key.Home => 0,
            Core.Input.Key.End => picker.Colors.Count - 1,
            _ => int.MinValue,
        };

        if (to == int.MinValue || picker.Colors.Count == 0)
        {
            return false;
        }

        picker.Choose(Math.Clamp(to, 0, picker.Colors.Count - 1));
        return true;
    }

    /// <summary>Lights the swatch under the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit swatch changed.</returns>
    internal static bool Hover(ElementHost host, ColorPicker picker, double x, double y)
    {
        var swatch = SwatchPainter.At(host.Look, picker.Bounds, picker.Colors.Count, picker.Columns, x, y);
        if (swatch == picker.HoverSwatch)
        {
            return false;
        }

        picker.HoverSwatch = swatch;
        picker.Invalidate(false);
        return true;
    }

    /// <summary>Gets the name a reader speaks for the chosen colour: its name, else its hex code.</summary>
    /// <param name="picker">The picker.</param>
    /// <returns>The name.</returns>
    internal static string NameOf(ColorPicker picker)
    {
        var index = picker.SelectedIndex;
        return index >= 0 && index < picker.ColorNames.Count ? picker.ColorNames[index] : Hex(picker.SelectedColor);
    }

    /// <summary>Writes a colour as a hex code such as #3D6FB6.</summary>
    /// <param name="argb">The colour.</param>
    /// <returns>The code.</returns>
    internal static string Hex(uint argb) => $"#{argb & ColorBits:X6}";
}
