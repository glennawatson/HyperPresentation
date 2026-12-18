// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and drives colour pickers.</summary>
public static class ElementColors
{
    /// <summary>The bits that hold a colour's red, green and blue.</summary>
    private const uint ColorBits = 0x00FFFFFF;

    /// <summary>The alpha of a colour that is not see-through.</summary>
    private const uint Opaque = 0xFF000000;

    /// <summary>The digits of a hex code without alpha.</summary>
    private const int ShortDigits = 6;

    /// <summary>The digits of a hex code with alpha.</summary>
    private const int LongDigits = 8;

    /// <summary>Measures a colour picker.</summary>
    /// <param name="look">The look.</param>
    /// <param name="picker">The picker.</param>
    /// <returns>The size.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public static ControlSize Measure(ControlLook look, ColorPicker picker) => SwatchPainter.Measure(look, picker.SwatchCount, picker.Columns);

    /// <summary>Draws a colour picker's swatches, then the one that opens the editor when it is allowed.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="state">Its state.</param>
    public static void Draw(IFramePass pass, ElementHost host, ColorPicker picker, ControlState state)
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

        if (picker.AllowCustom)
        {
            DrawCustom(pass, look, picker, chosen, state);
        }
    }

    /// <summary>Chooses the swatch under a click, or opens the editor when the click is on the swatch that opens it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="x">The click's x.</param>
    /// <param name="y">The click's y.</param>
    public static void Click(ElementHost host, ColorPicker picker, double x, double y)
    {
        var index = SwatchPainter.At(host.Look, picker.Bounds, picker.SwatchCount, picker.Columns, x, y);
        if (picker.AllowCustom && index == picker.Colors.Count)
        {
            OpenCustom(host, picker);
            return;
        }

        picker.Choose(index);
    }

    /// <summary>Lets a colour picker use a key: Left and Right choose the next swatch, Up and Down the one a row away, Home and End the ends.</summary>
    /// <param name="picker">The picker.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(ColorPicker picker, Key key)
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

    /// <summary>Lets a colour picker use a key; as for <see cref="Key(ColorPicker, Key)"/>, and Enter or Space open the editor when it is allowed.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(ElementHost host, ColorPicker picker, Key key)
    {
        if (picker.AllowCustom && key is Core.Input.Key.Enter or Core.Input.Key.Space)
        {
            OpenCustom(host, picker);
            return true;
        }

        return Key(picker, key);
    }

    /// <summary>Opens a picker's colour editor under it, starting on the chosen colour, or on black when none is.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    public static void OpenCustom(ElementHost host, ColorPicker picker)
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(picker);
        if (!picker.IsEnabled)
        {
            return;
        }

        picker.CustomEditor.Color = picker.SelectedColor == 0 ? Opaque : picker.SelectedColor;
        if (picker.CustomPopover is { } popover)
        {
            host.ShowPopover(popover, picker);
        }
    }

    /// <summary>Lights the swatch under the pointer.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit swatch changed.</returns>
    public static bool Hover(ElementHost host, ColorPicker picker, double x, double y)
    {
        var swatch = SwatchPainter.At(host.Look, picker.Bounds, picker.SwatchCount, picker.Columns, x, y);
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
    public static string NameOf(ColorPicker picker)
    {
        var index = picker.SelectedIndex;
        return index >= 0 && index < picker.ColorNames.Count ? picker.ColorNames[index] : Hex(picker.SelectedColor);
    }

    /// <summary>Writes a colour as a hex code such as #3D6FB6.</summary>
    /// <param name="argb">The colour.</param>
    /// <returns>The code.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string Hex(uint argb) => Hex(argb, false);

    /// <summary>Writes a colour as a hex code, with its alpha first when asked, such as #803D6FB6.</summary>
    /// <param name="argb">The colour.</param>
    /// <param name="withAlpha">Whether to write the alpha.</param>
    /// <returns>The code.</returns>
    public static string Hex(uint argb, bool withAlpha)
    {
        Span<char> buffer = stackalloc char[LongDigits + 1];
        return new(buffer[..WriteHex(argb, withAlpha, buffer)]);
    }

    /// <summary>Writes a colour as a hex code into a buffer without allocating.</summary>
    /// <param name="argb">The colour.</param>
    /// <param name="withAlpha">Whether to write the alpha.</param>
    /// <param name="destination">Where to write; nine characters always fit.</param>
    /// <returns>The number of characters written, or 0 when the buffer is too small.</returns>
    public static int WriteHex(uint argb, bool withAlpha, Span<char> destination)
    {
        var length = withAlpha ? LongDigits + 1 : ShortDigits + 1;
        if (destination.Length < length)
        {
            return 0;
        }

        destination[0] = '#';
        _ = (withAlpha ? argb : argb & ColorBits).TryFormat(destination[1..], out _, withAlpha ? "X8" : "X6", CultureInfo.InvariantCulture);
        return length;
    }

    /// <summary>Reads a hex code of six digits (RRGGBB) or eight (AARRGGBB), with or without the hash.</summary>
    /// <param name="text">The code.</param>
    /// <param name="argb">The colour as ARGB; a code of six digits is solid.</param>
    /// <param name="hasAlpha">Whether the code had an alpha.</param>
    /// <returns><see langword="true"/> when the text is a whole code.</returns>
    public static bool TryParseHex(ReadOnlySpan<char> text, out uint argb, out bool hasAlpha)
    {
        var digits = text.Trim();
        digits = digits.StartsWith('#') ? digits[1..] : digits;
        hasAlpha = digits.Length == LongDigits;
        if ((digits.Length == ShortDigits || hasAlpha) && uint.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var value))
        {
            argb = hasAlpha ? value : value | Opaque;
            return true;
        }

        argb = 0;
        hasAlpha = false;
        return false;
    }

    /// <summary>Draws the swatch that opens the editor: after the colours, showing the chosen colour when it is not one of them.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="chosen">The place of the chosen colour in the set, or -1.</param>
    /// <param name="state">The picker's state.</param>
    private static void DrawCustom(IFramePass pass, ControlLook look, ColorPicker picker, int chosen, ControlState state)
    {
        var index = picker.Colors.Count;
        var cell = SwatchPainter.Bounds(look, picker.Bounds, index, picker.Columns);
        var swatch = index == picker.HoverSwatch ? ControlState.Hovered : ControlState.None;
        if (chosen < 0 && picker.SelectedColor != 0)
        {
            swatch |= ControlState.Checked;
            swatch |= Shades.Has(state, ControlState.Focused) ? ControlState.Focused : ControlState.None;
            SwatchPainter.Draw(pass, look, cell, picker.SelectedColor, swatch);
            return;
        }

        SwatchPainter.DrawCustom(pass, look, cell, swatch);
    }
}
