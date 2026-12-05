// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperUI.Controls.Painting;
using HyperUI.Core.Layout;
using HyperUI.Windowing.Rendering;

namespace HyperUI.Controls.Elements;

/// <summary>
/// Draws a host's element tree into a frame: each element by its kind and state, then an open combo box list and a tool tip
/// over everything. Drawing allocates nothing; text and shapes come from the caches of the look.
/// </summary>
public static class ElementPainter
{
    /// <summary>Lays the tree out if it changed and draws it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    public static void Paint(IFramePass pass, ElementHost host)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(host);
        _ = ElementLayout.Update(host);
        Draw(pass, host, host.Content);
        if (host.OpenList is { } combo)
        {
            DrawList(pass, host, combo);
        }

        if (host.ToolTipShown && host.Hovered is { ToolTip.Length: > 0 } tipped)
        {
            DrawToolTip(pass, host, tipped);
        }

        host.Painted();
        host.Reader?.Sync();
    }

    /// <summary>Gets the state an element is drawn in.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <returns>The state.</returns>
    public static ControlState StateOf(ElementHost host, Element element)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (!ElementInput.IsUsable(element))
        {
            return ControlState.Disabled;
        }

        var state = ControlState.None;
        if (host.Hovered == element)
        {
            state |= host.Pressed == element ? ControlState.Hovered | ControlState.Pressed : ControlState.Hovered;
        }

        if (host.Focused == element && (host.FocusVisible || element is TextField))
        {
            state |= ControlState.Focused;
        }

        return state;
    }

    /// <summary>Draws an element and what is in it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    private static void Draw(IFramePass pass, ElementHost host, Element element)
    {
        if (!element.IsVisible)
        {
            return;
        }

        if (element is not Panel panel)
        {
            DrawControl(pass, host, element, StateOf(host, element));
            return;
        }

        if (panel is Group group)
        {
            DrawGroup(pass, host, group);
        }

        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            Draw(pass, host, children[i]);
        }
    }

    /// <summary>Draws a group's heading and frame.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="group">The group.</param>
    private static void DrawGroup(IFramePass pass, ElementHost host, Group group)
    {
        var look = host.Look;
        var heading = ElementLayout.HeadingHeight(look, group);
        if (heading > 0)
        {
            LabelPainter.Draw(pass, look, group.Bounds with { Height = heading }, group.Title, LabelKind.Heading, StateOf(host, group));
        }

        SurfacePainter.Group(pass, look, ElementLayout.FrameOf(look, group, group.Bounds));
    }

    /// <summary>Draws a control that is not a panel.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The control.</param>
    /// <param name="state">Its state.</param>
    private static void DrawControl(IFramePass pass, ElementHost host, Element element, ControlState state)
    {
        var look = host.Look;
        var bounds = element.Bounds;
        switch (element)
        {
            case Label label:
            {
                LabelPainter.Draw(pass, look, bounds, label.Text, label.Kind, state);
                break;
            }

            case Button button:
            {
                ButtonPainter.Draw(pass, look, bounds, button.Text, button.IsDefault ? state | ControlState.Default : state);
                break;
            }

            case CheckBox check:
            {
                CheckPainter.CheckBox(pass, look, bounds, check.Text, check.IsChecked ? state | ControlState.Checked : state);
                break;
            }

            case RadioButton radio:
            {
                CheckPainter.Radio(pass, look, bounds, radio.Text, radio.IsChecked ? state | ControlState.Checked : state);
                break;
            }

            default:
            {
                DrawField(pass, host, element, state);
                break;
            }
        }
    }

    /// <summary>Draws a field, slider, bar, combo box or separator.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The control.</param>
    /// <param name="state">Its state.</param>
    private static void DrawField(IFramePass pass, ElementHost host, Element element, ControlState state)
    {
        var look = host.Look;
        var bounds = element.Bounds;
        switch (element)
        {
            case TextField field:
            {
                KeepCaretInView(look, field);
                TextFieldPainter.Draw(pass, look, bounds, new(field.Text, field.Placeholder, field.Caret, 0, 0, field.Scroll), state);
                break;
            }

            case Slider slider:
            {
                SliderPainter.Draw(pass, look, bounds, slider.Fraction, state);
                break;
            }

            case ProgressBar progress:
            {
                ProgressPainter.Draw(pass, look, bounds, progress.Value, state);
                break;
            }

            case ComboBox combo:
            {
                ComboBoxPainter.Draw(pass, look, bounds, combo.SelectedText, host.OpenList == combo ? state | ControlState.Checked : state);
                break;
            }

            case Separator:
            {
                SurfacePainter.Separator(pass, look, bounds);
                break;
            }

            default:
            {
                // An element of a kind this painter does not know draws nothing; an app draws its own kinds itself.
                break;
            }
        }
    }

    /// <summary>Scrolls a text field so its caret is inside it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    private static void KeepCaretInView(ControlLook look, TextField field)
    {
        var width = TextFieldPainter.TextArea(look, field.Bounds).Width;
        var caret = look.Text.Measure(field.Text, field.Caret, look.Body);
        var least = Math.Max(0, caret - width + look.Metrics.FocusLine);

        // The least scroll wins when a field is narrower than the caret line, which would otherwise ask for a scroll past the caret.
        field.Scroll = Math.Max(least, Math.Min(field.Scroll, caret));
    }

    /// <summary>Draws the open list of a combo box.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="combo">The combo box.</param>
    private static void DrawList(IFramePass pass, ElementHost host, ComboBox combo)
    {
        var look = host.Look;
        var list = ElementLayout.ListOf(host, combo);
        var gap = ElementLayout.ListGap(look);
        var row = look.Metrics.RowHeight;
        MenuPainter.Popup(pass, look, list);
        for (var i = 0; i < combo.Items.Count; i++)
        {
            var state = i == combo.SelectedIndex ? ControlState.Checked : ControlState.None;
            state |= i == host.ListHighlight ? ControlState.Hovered : ControlState.None;
            var bounds = new LayoutRect(list.X + gap, list.Y + gap + (i * row), list.Width - gap - gap, row);
            MenuPainter.Row(pass, look, bounds, new(combo.Items[i], string.Empty, true, false), state);
        }
    }

    /// <summary>Draws the tool tip of the element under the pointer, below it and inside the viewport.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    private static void DrawToolTip(IFramePass pass, ElementHost host, Element element)
    {
        var look = host.Look;
        var size = TooltipPainter.Measure(look, element.ToolTip);
        var viewport = host.Viewport;
        var x = Math.Clamp(element.Bounds.X, viewport.X, Math.Max(viewport.X, viewport.Right - size.Width));
        var below = element.Bounds.Bottom + look.Metrics.Spacing;
        var y = below + size.Height > viewport.Bottom ? element.Bounds.Y - look.Metrics.Spacing - size.Height : below;
        TooltipPainter.Draw(pass, look, new(x, y, size.Width, size.Height), element.ToolTip);
    }
}
