// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Input;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, draws and drives time pickers.</summary>
internal static class ElementTimes
{
    /// <summary>The characters a time picker leaves room for, such as "12:30 PM".</summary>
    private const int TimeColumns = 9;

    /// <summary>The characters of the minutes.</summary>
    private const int PartLength = 2;

    /// <summary>Measures a time picker: room for a 12 hour time with its mark, and the stepper.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The size.</returns>
    internal static ControlSize Measure(ControlLook look) =>
        new(TextFieldPainter.Measure(look, TimeColumns).Width + StepperPainter.Width(look), look.Metrics.ControlHeight);

    /// <summary>Draws a time picker as a field with a stepper, the part the keyboard is on selected while it has the keyboard.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="state">Its state.</param>
    internal static void Draw(IFramePass pass, ElementHost host, TimePicker picker, ControlState state)
    {
        var look = host.Look;
        var hours = Math.Max(0, picker.HourLength);
        var focused = Shades.Has(state, ControlState.Focused);
        var start = picker.Part == 0 ? 0 : hours + 1;
        var length = picker.Part == 0 ? hours : Math.Min(PartLength, picker.Shown.Length - start);
        var content = new TextFieldContent(picker.Shown, string.Empty, -1, start, focused ? length : 0, 0) { EndRoom = StepperPainter.Width(look) };
        TextFieldPainter.Draw(pass, look, picker.Bounds, content, state, host.Clip);
        StepperPainter.Draw(pass, look, picker.Bounds, state);
    }

    /// <summary>Acts on a click on a time picker: the stepper steps the part the keyboard is on, the text chooses the part under it.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="x">The click's x.</param>
    /// <param name="y">The click's y.</param>
    internal static void Click(ElementHost host, TimePicker picker, double x, double y)
    {
        var look = host.Look;
        if (StepperPainter.Bounds(look, picker.Bounds).Contains(x, y))
        {
            picker.Step(Now(host), StepperPainter.DirectionAt(look, picker.Bounds, x, y));
            return;
        }

        var text = TextFieldPainter.TextArea(look, picker.Bounds, StepperPainter.Width(look));
        var colon = text.X + look.Text.Measure(picker.Shown, Math.Max(0, picker.HourLength), look.Body);
        picker.Part = x <= colon ? 0 : 1;
        picker.Typed = 0;
        picker.Invalidate(false);
    }

    /// <summary>Lets a time picker use a key: Up and Down step the part, Left and Right move between the parts.</summary>
    /// <param name="host">The host.</param>
    /// <param name="picker">The picker.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    internal static bool Key(ElementHost host, TimePicker picker, Key key)
    {
        switch (key)
        {
            case Core.Input.Key.Up or Core.Input.Key.Down:
            {
                picker.Step(Now(host), key == Core.Input.Key.Up ? 1 : -1);
                return true;
            }

            case Core.Input.Key.Left or Core.Input.Key.Right:
            {
                picker.Part = key == Core.Input.Key.Left ? 0 : 1;
                picker.Typed = 0;
                picker.Invalidate(false);
                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Lets a time picker take a typed digit.</summary>
    /// <param name="picker">The picker.</param>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it was a digit.</returns>
    internal static bool Type(TimePicker picker, System.Text.Rune character)
    {
        if (!System.Text.Rune.IsDigit(character) || character.Value > '9')
        {
            return false;
        }

        picker.TypeDigit(TimeOnly.MinValue, character.Value - '0');
        return true;
    }

    /// <summary>Gets the time now, from the host's clock.</summary>
    /// <param name="host">The host.</param>
    /// <returns>The time.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static TimeOnly Now(ElementHost host) => TimeOnly.FromDateTime(host.Time.GetLocalNow().DateTime);
}
