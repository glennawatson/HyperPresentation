// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Animation;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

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
        var moving = StoryboardRuns.Advance(host);
        _ = ElementLayout.Update(host);
        host.Clip = default;
        host.IsAnimating = moving;
        Draw(pass, host, host.Content);
        DrawDialogs(pass, host);
        DrawPopups(pass, host);

        if (host.IsMenuOpen)
        {
            ElementMenus.Draw(pass, host);
        }

        if (host.OpenList is { } combo)
        {
            DrawList(pass, host, combo);
        }

        _ = host.ExpireToast();
        if (host.Toast is { } toast)
        {
            ElementToasts.Draw(pass, host, toast);
        }

        if (host.ToolTipShown && host.Hovered is { } tipped && ElementToolTips.TextOf(tipped) is { Length: > 0 } tip)
        {
            ElementToolTips.Draw(pass, host, tipped, tip);
        }

        host.Painted();
        host.Reader?.Sync();
    }

    /// <summary>Gets the state an element is drawn in.</summary>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <returns>The state.</returns>
    public static ControlState StateOf(ElementHost host, IElement element)
    {
        ArgumentNullException.ThrowIfNull(host);
        if (!ElementInput.IsUsable(element))
        {
            return ControlState.Disabled | ElementBars.FlatState(element);
        }

        var state = ElementBars.FlatState(element);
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
    private static void Draw(IFramePass pass, ElementHost host, IElement element)
    {
        // A control scrolled out of view is not drawn at all, so a long scrolled form costs only what shows.
        if (!element.IsVisible || (host.Clip.Width > 0 && !host.Clip.Intersects(element.Bounds)))
        {
            return;
        }

        if (element.ElementState.Opacity >= 1)
        {
            DrawStyled(pass, host, element);
            return;
        }

        // A layer holds no other, so one inside another ends it, is drawn at both strengths together, and lets it go on after.
        var around = host.Opacity;
        var within = around * element.ElementState.Opacity;
        if (within <= 0)
        {
            return;
        }

        host.Opacity = within;
        pass.SetOpacity(within);
        try
        {
            DrawStyled(pass, host, element);
        }
        finally
        {
            host.Opacity = around;
            pass.SetOpacity(around);
        }
    }

    /// <summary>Draws an element and what is in it, with the look its style gives it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    private static void DrawStyled(IFramePass pass, ElementHost host, IElement element)
    {
        var around = host.Look;
        host.DrawWith(ElementStyles.LookOf(around, element.ElementState));
        try
        {
            DrawKind(pass, host, element);
        }
        finally
        {
            host.DrawWith(around);
        }
    }

    /// <summary>Draws an element by its kind, with the look its style gave it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    private static void DrawKind(IFramePass pass, ElementHost host, IElement element)
    {
        if (DrawSpecial(pass, host, element))
        {
            return;
        }

        if (element is not IPanel panel)
        {
            DrawControl(pass, host, element, StateOf(host, element));
            return;
        }

        if (panel is Group group)
        {
            DrawGroup(pass, host, group);
        }
        else if (panel is Card card)
        {
            SurfacePainter.Card(pass, host.Look, card.Bounds);
        }
        else
        {
            ElementStyles.Fill(pass, host.Look, panel);
        }

        DrawChildren(pass, host, panel);
    }

    /// <summary>Draws the panels that draw their own way: scrolled views, menu bars and tab views.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the element was one of them and is drawn.</returns>
    private static bool DrawSpecial(IFramePass pass, ElementHost host, IElement element)
    {
        switch (element)
        {
            case ScrollView scroll:
            {
                DrawScroll(pass, host, scroll);
                return true;
            }

            case MenuBar bar:
            {
                ElementMenus.DrawBar(pass, host, bar);
                return true;
            }

            case Expander or SplitView or MenuButton or Carousel:
            {
                DrawParts(pass, host, (IPanel)element);
                return true;
            }

            case ToolBar or StatusBar:
            {
                SurfacePainter.Bar(pass, host.Look, element.Bounds, ElementBars.EdgeOf(element));
                DrawChildren(pass, host, (IPanel)element);
                if (element is ToolBar { More: { Width: > 0 } more })
                {
                    ToolButtonPainter.Draw(pass, host.Look, more, Shapes.GlyphKind.ChevronDown, StateOf(host, element));
                }

                return true;
            }

            case InfoBar info:
            {
                InfoBarPainter.Draw(pass, host.Look, info.Bounds, ElementInfoBars.FaceOf(host.Look, info, StateOf(host, info)));
                DrawChildren(pass, host, info);
                return true;
            }

            case TabView tabs:
            {
                TabStrip.Draw(pass, host.Look, tabs, StateOf(host, tabs), host.Clip);
                if (tabs.SelectedPage is { } page)
                {
                    Draw(pass, host, page);
                }

                return true;
            }

            default:
            {
                return false;
            }
        }
    }

    /// <summary>Draws a panel's children that show.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="panel">The panel.</param>
    private static void DrawChildren(IFramePass pass, ElementHost host, IPanel panel)
    {
        var children = panel.Children;
        for (var i = 0; i < children.Count; i++)
        {
            if (ElementPanels.Shows(panel, children[i]))
            {
                Draw(pass, host, children[i]);
            }
        }
    }

    /// <summary>Gets a check box's state: ticked when on, barred when mixed.</summary>
    /// <param name="check">The check box.</param>
    /// <param name="state">Its other states.</param>
    /// <returns>The state.</returns>
    private static ControlState CheckState(CheckBox check, ControlState state)
    {
        if (check.IsIndeterminate)
        {
            return state | ControlState.Mixed;
        }

        return check.IsChecked ? state | ControlState.Checked : state;
    }

    /// <summary>Draws an expander's heading and, when open, its children; or a split view's panes and divider.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="panel">The expander or split view.</param>
    private static void DrawParts(IFramePass pass, ElementHost host, IPanel panel)
    {
        var state = StateOf(host, panel);
        if (panel is MenuButton button)
        {
            var open = host.IsMenuOpen && host.Menus[0].Source == button;
            MenuButtonPainter.Draw(pass, host.Look, button.Bounds, ButtonFace.Of(host.Look, button.IconName, button.Glyph), button.Text, button.IsSplit, open ? state | ControlState.Checked : state);
            return;
        }

        if (panel is Expander expander)
        {
            ExpanderPainter.Draw(pass, host.Look, ExpanderPainter.HeaderBounds(host.Look, expander.Bounds), expander.Header, expander.IsExpanded, state);
            if (!expander.IsExpanded)
            {
                return;
            }
        }

        DrawChildren(pass, host, panel);
        if (panel is SplitView { Divider.Width: > 0 } split)
        {
            DividerPainter.Draw(pass, host.Look, split.Divider, state);
        }
        else if (panel is Carousel carousel)
        {
            ElementCarousels.DrawStrip(pass, host.Look, carousel, state);
        }
    }

    /// <summary>Dims the window and draws a dialog over it: its frame and shadow, its heading and its controls.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="dialog">The dialog.</param>
    private static void DrawDialog(IFramePass pass, ElementHost host, Dialog dialog)
    {
        var look = host.Look;
        pass.FillRect(host.Viewport, Shades.Scrim(look.Palette));
        MenuPainter.Popup(pass, look, dialog.Bounds);
        if (!string.IsNullOrEmpty(dialog.Title))
        {
            var content = ElementLayout.ContentOf(look, dialog, dialog.Bounds);
            var heading = LabelPainter.Measure(look, dialog.Title, LabelKind.Heading).Height;
            var top = content.Y - ElementLayout.DialogHeading(look, dialog);
            LabelPainter.Draw(pass, look, new(content.X, top, content.Width, heading), dialog.Title, LabelKind.Heading, ControlState.None);
        }

        var children = dialog.Children;
        for (var i = 0; i < children.Count; i++)
        {
            Draw(pass, host, children[i]);
        }
    }

    /// <summary>Draws a scrolled view's content inside its bounds, and its scroll bar when the content overflows.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="scroll">The view.</param>
    private static void DrawScroll(IFramePass pass, ElementHost host, ScrollView scroll)
    {
        var outer = host.Clip;
        var shown = ElementLayout.ScrolledArea(host.Look, scroll, scroll.Bounds);
        var inner = Clipping.Within(shown, outer);
        host.Clip = inner;
        pass.SetClip(inner);
        var children = scroll.Children;
        for (var i = 0; i < children.Count; i++)
        {
            Draw(pass, host, children[i]);
        }

        host.Clip = outer;
        Clipping.Restore(pass, outer);
        var bounds = scroll.Bounds;
        var view = ElementLayout.ScrolledArea(host.Look, scroll, bounds);
        var width = host.Look.Metrics.ScrollBarWidth;
        var options = new ScrollBarOptions(scroll.BarVisibility, scroll.ThumbSize);
        var down = new LayoutRect(bounds.Right - width, bounds.Y, width, view.Height);
        ScrollPainter.Draw(pass, host.Look, down, new(Share(scroll.Scroll, scroll.Extent), Share(view.Height, scroll.Extent), true), ControlState.None, options);
        var across = new LayoutRect(bounds.X, bounds.Bottom - width, view.Width, width);
        ScrollPainter.Draw(pass, host.Look, across, new(Share(scroll.ScrollAcross, scroll.ExtentAcross), Share(view.Width, scroll.ExtentAcross), false), ControlState.None, options);
    }

    /// <summary>Gets a part of a whole as a share, where a whole that is not there is all shown.</summary>
    /// <param name="part">The part.</param>
    /// <param name="whole">The whole.</param>
    /// <returns>The share; 1 for a whole of nothing.</returns>
    private static double Share(double part, double whole) => whole > 0 ? part / whole : 1;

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
    private static void DrawControl(IFramePass pass, ElementHost host, IElement element, ControlState state)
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
                ButtonPainter.Draw(pass, look, bounds, ButtonFace.Of(look, button.IconName, button.Glyph), button.Text, button.IsDefault ? state | ControlState.Default : state);
                break;
            }

            case CheckBox check:
            {
                CheckPainter.CheckBox(pass, look, bounds, check.Text, CheckState(check, state));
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
    private static void DrawField(IFramePass pass, ElementHost host, IElement element, ControlState state)
    {
        var look = host.Look;
        var bounds = element.Bounds;
        switch (element)
        {
            case TextField field:
            {
                DrawTextField(pass, host, field, ElementTextInput.StateOf(field, state));
                break;
            }

            case Slider slider:
            {
                SliderPainter.Draw(pass, look, bounds, slider.Fraction, state, slider.IsVertical, slider.ShowTicks ? slider.Steps : 0);
                break;
            }

            case ProgressBar { IsIndeterminate: true }:
            {
                ProgressPainter.DrawRunning(pass, look, bounds, host.Clock, state);
                host.IsAnimating |= !look.ReduceMotion;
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

            case ListView list:
            {
                list.Scroll = Math.Clamp(list.Scroll, 0, ListPainter.MostScroll(look, bounds, list.Items.Count));
                var content = new ListContent(list.Items, list.SelectedIndex, list.HoverRow, list.Scroll)
                {
                    Checked = list.IsMultiSelect ? list.CheckedRows : null,
                    Bars = new(list.BarVisibility, list.ThumbSize),
                };
                ListPainter.Draw(pass, look, bounds, content, state, host.Clip);
                break;
            }

            default:
            {
                ElementKinds.Draw(pass, host, element, state);
                break;
            }
        }
    }

    /// <summary>Draws a text field: its box, one line or several, the clear button of a search, and its error message under it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="field">The field.</param>
    /// <param name="state">Its state.</param>
    private static void DrawTextField(IFramePass pass, ElementHost host, TextField field, ControlState state)
    {
        var look = host.Look;
        if (field.Kind == TextFieldKind.MultiLine)
        {
            ElementTextArea.Draw(pass, host, field, state);
        }
        else
        {
            KeepCaretInView(look, field);
            var room = ElementTextInput.EndRoom(look, field);
            var content = ElementTextInput.ContentOf(field, field.Placeholder, field.Scroll, room);
            TextFieldPainter.Draw(pass, look, ElementTextInput.BoxOf(look, field), content, state, host.Clip);
            if (room > 0)
            {
                ButtonPainter.GlyphIn(pass, look, ElementTextInput.ClearBounds(look, field), Shapes.GlyphKind.Close, look.Palette.View.InactiveForeground);
            }
        }

        if (field.Error.Length == 0)
        {
            return;
        }

        var box = ElementTextInput.BoxOf(look, field);
        var message = new LayoutRect(box.X, box.Bottom, box.Width, ElementTextInput.ErrorHeight(look));
        Labels.Leading(pass, look, message, field.Error, look.Palette.View.NegativeForeground, look.Body);
    }

    /// <summary>Scrolls a text field so its caret is inside it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    private static void KeepCaretInView(ControlLook look, TextField field)
    {
        var width = TextFieldPainter.TextArea(look, ElementTextInput.BoxOf(look, field), ElementTextInput.EndRoom(look, field)).Width;
        var caret = look.Text.Measure(field.Composed.Text, field.Composed.Caret, look.Body);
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

    /// <summary>Draws every open dialog in stacking order.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    private static void DrawDialogs(IFramePass pass, ElementHost host)
    {
        for (var i = 0; i < host.StackedDialogs.Count; i++)
        {
            DrawDialog(pass, host, (Dialog)host.StackedDialogs[i].Root);
        }

        if (host.Dialog is not { } dialog)
        {
            return;
        }

        DrawDialog(pass, host, dialog);
    }

    /// <summary>Draws every open popup in stacking order.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    private static void DrawPopups(IFramePass pass, ElementHost host)
    {
        for (var i = 0; i < host.StackedPopups.Count; i++)
        {
            var lower = host.StackedPopups[i].Root;
            MenuPainter.Popup(pass, host.Look, lower.Bounds);
            Draw(pass, host, lower);
        }

        if (host.Popup is { } popup)
        {
            MenuPainter.Popup(pass, host.Look, popup.Bounds);
            Draw(pass, host, popup);
        }

        if (host.HoverCard is not { } card)
        {
            return;
        }

        MenuPainter.Popup(pass, host.Look, card.Bounds);
        Draw(pass, host, card);
    }
}
