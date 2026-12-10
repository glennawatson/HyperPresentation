// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>Draws every control in the soft and Breeze schemes, light and dark, and writes the frames out as pictures beside the test binaries.</summary>
public sealed class GalleryTests
{
    /// <summary>The frame width.</summary>
    private const int FrameWidth = 820;

    /// <summary>The frame height.</summary>
    private const int FrameHeight = 640;

    /// <summary>The level the slider and progress bar show.</summary>
    private const double Level = 0.6;

    /// <summary>How much of the whole a scroll bar's view shows.</summary>
    private const double Shown = 0.3;

    /// <summary>The scale the gallery is drawn at.</summary>
    private const double Scale = 1.25;

    /// <summary>Verifies that the gallery draws in both schemes, filling the window with its own background.</summary>
    /// <param name="dark">Whether to draw the dark scheme.</param>
    /// <param name="breeze">Whether to draw KDE's Breeze instead of HyperPresentation's soft scheme.</param>
    /// <param name="cancellationToken">Cancels saving the picture.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task Gallery_DrawsEveryControl(bool dark, bool breeze, CancellationToken cancellationToken)
    {
        using var frame = new CpuFrame(FrameWidth, FrameHeight);
        var palette = breeze ? BreezePalettes.For(dark) : SoftPalettes.For(dark);
        using var text = new FontTextPainter(frame.Backend.Surfaces);
        var look = new ControlLook(palette, ControlMetrics.For(Scale), frame.Shapes, text);
        using (var pass = frame.Backend.BeginFrame())
        {
            Draw(pass, look);
        }

        await frame.SaveAsync($"gallery-{(breeze ? "breeze" : "soft")}-{(dark ? "dark" : "light")}.png", cancellationToken);
        await Assert.That(frame.Pixel(FrameWidth - 1, FrameHeight - 1)).IsEqualTo(palette.Window.Background);
    }

    /// <summary>Draws the gallery.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    private static void Draw(IFramePass pass, ControlLook look)
    {
        var m = look.Metrics;
        SurfacePainter.Window(pass, look, new(0, 0, FrameWidth, FrameHeight));
        var tabs = TabPainter.Measure(look, "Settings");
        TabPainter.Strip(pass, look, new(0, 0, FrameWidth, tabs.Height));
        TabPainter.Draw(pass, look, new(0, 0, tabs.Width, tabs.Height), "Settings", ControlState.Checked);
        TabPainter.Draw(pass, look, new(tabs.Width, 0, tabs.Width, tabs.Height), "Reading", ControlState.Hovered);
        TabPainter.Draw(pass, look, new(tabs.Width + tabs.Width, 0, tabs.Width, tabs.Height), "Notes", ControlState.None);

        var x = (double)m.Margin;
        var y = tabs.Height + m.Margin;
        var row = m.ControlHeight + m.Spacing;
        Buttons(pass, look, x, y);
        y += row;
        Tools(pass, look, x, y);
        y += row;
        Checks(pass, look, x, y);
        y += row;
        var field = TextFieldPainter.Measure(look, (int)(FrameWidth / (double)m.TextSize / Scale));
        TextFieldPainter.Draw(pass, look, new(x, y, field.Width, field.Height), new("Search the text", string.Empty, 1, 0, 0, 0), ControlState.Focused);
        y += row;
        TextFieldPainter.Draw(pass, look, new(x, y, field.Width, field.Height), new(string.Empty, "Type a name", -1, 0, 0, 0), ControlState.None);
        y += row;
        var slider = SliderPainter.Measure(look);
        SliderPainter.Draw(pass, look, new(x, y, slider.Width, slider.Height), Level, ControlState.Hovered);
        ProgressPainter.Draw(pass, look, new(x + slider.Width + m.Margin, y, slider.Width, slider.Height), Level, ControlState.None);
        y += row;
        var combo = ComboBoxPainter.Measure(look, slider.Width);
        ComboBoxPainter.Draw(pass, look, new(x, y, combo.Width, combo.Height), "Breeze Light", ControlState.None);
        LabelPainter.Draw(pass, look, new(x + combo.Width + m.Margin, y, slider.Width, combo.Height), "Choose a colour scheme", LabelKind.Hint, ControlState.None);
        y += row + m.Margin;
        Menu(pass, look, x, y);
        var bar = new LayoutRect(FrameWidth - m.ScrollBarWidth - m.Spacing, tabs.Height + m.Spacing, m.ScrollBarWidth, FrameHeight >> 1);
        ScrollPainter.Draw(pass, look, bar, Shown, Shown, ControlState.None);
        ScrollPainter.Draw(pass, look, bar with { X = bar.X - m.ScrollBarWidth - m.Spacing }, Shown, Shown, ControlState.Hovered);
    }

    /// <summary>Draws a row of push buttons in their states.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="x">The left.</param>
    /// <param name="y">The top.</param>
    private static void Buttons(IFramePass pass, ControlLook look, double x, double y)
    {
        var size = ButtonPainter.Measure(look, "Open file");
        var step = size.Width + look.Metrics.Spacing;
        ButtonPainter.Draw(pass, look, new(x, y, size.Width, size.Height), "Open file", ControlState.Default);
        ButtonPainter.Draw(pass, look, new(x + step, y, size.Width, size.Height), "Cancel", ControlState.None);
        ButtonPainter.Draw(pass, look, new(x + step + step, y, size.Width, size.Height), "Hovered", ControlState.Hovered);
        ButtonPainter.Draw(pass, look, new(x + step + step + step, y, size.Width, size.Height), "Pressed", ControlState.Pressed);
        ButtonPainter.Draw(pass, look, new(x + step + step + step + step, y, size.Width, size.Height), "Focused", ControlState.Focused);
        ButtonPainter.Draw(pass, look, new(x + step + step + step + step + step, y, size.Width, size.Height), "Disabled", ControlState.Disabled);
    }

    /// <summary>Draws a row of tool buttons.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="x">The left.</param>
    /// <param name="y">The top.</param>
    private static void Tools(IFramePass pass, ControlLook look, double x, double y)
    {
        var side = look.Metrics.ControlHeight;
        var step = side + look.Metrics.Spacing;
        ToolButtonPainter.Draw(pass, look, new(x, y, side, side), GlyphKind.Plus, ControlState.None);
        ToolButtonPainter.Draw(pass, look, new(x + step, y, side, side), GlyphKind.Minus, ControlState.Hovered);
        ToolButtonPainter.Draw(pass, look, new(x + step + step, y, side, side), GlyphKind.ChevronLeft, ControlState.Checked);
        ToolButtonPainter.Draw(pass, look, new(x + step + step + step, y, side, side), GlyphKind.ChevronRight, ControlState.Disabled);
        var label = ToolButtonPainter.Measure(look, "Highlight");
        ToolButtonPainter.Draw(pass, look, new(x + step + step + step + step, y, label.Width, side), "Highlight", ControlState.Hovered);
        ButtonPainter.Draw(pass, look, new(x + step + step + step + step + label.Width + look.Metrics.Spacing, y, side, side), GlyphKind.Close, ControlState.None);
    }

    /// <summary>Draws a row of check boxes and radio buttons.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="x">The left.</param>
    /// <param name="y">The top.</param>
    private static void Checks(IFramePass pass, ControlLook look, double x, double y)
    {
        var size = CheckPainter.Measure(look, "Checked");
        var step = size.Width + look.Metrics.Margin;
        var height = look.Metrics.ControlHeight;
        CheckPainter.CheckBox(pass, look, new(x, y, size.Width, height), "Checked", ControlState.Checked);
        CheckPainter.CheckBox(pass, look, new(x + step, y, size.Width, height), "Mixed", ControlState.Mixed);
        CheckPainter.CheckBox(pass, look, new(x + step + step, y, size.Width, height), "Empty", ControlState.Hovered);
        CheckPainter.Radio(pass, look, new(x + step + step + step, y, size.Width, height), "Chosen", ControlState.Checked | ControlState.Focused);
        CheckPainter.Radio(pass, look, new(x + step + step + step + step, y, size.Width, height), "Other", ControlState.None);
    }

    /// <summary>Draws an open menu with a tool tip beside it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="x">The left.</param>
    /// <param name="y">The top.</param>
    private static void Menu(IFramePass pass, ControlLook look, double x, double y)
    {
        var open = new MenuRow("Open recent", string.Empty, false, true);
        var save = new MenuRow("Save as", "Ctrl+Shift+S", false, false);
        var night = new MenuRow("Night mode", string.Empty, true, false);
        var width = MenuPainter.MeasureRow(look, save).Width;
        var rowHeight = look.Metrics.RowHeight;
        var gap = look.Metrics.Spacing >> 1;
        var height = rowHeight + rowHeight + rowHeight + MenuPainter.SeparatorHeight(look) + gap + gap;
        MenuPainter.Popup(pass, look, new(x, y, width + gap + gap, height));
        var rowX = x + gap;
        var rowY = y + gap;
        MenuPainter.Row(pass, look, new(rowX, rowY, width, rowHeight), open, ControlState.None);
        MenuPainter.Row(pass, look, new(rowX, rowY + rowHeight, width, rowHeight), save, ControlState.Hovered);
        MenuPainter.Separator(pass, look, new(rowX, rowY + rowHeight + rowHeight, width, MenuPainter.SeparatorHeight(look)));
        MenuPainter.Row(pass, look, new(rowX, rowY + rowHeight + rowHeight + MenuPainter.SeparatorHeight(look), width, rowHeight), night, ControlState.Checked);
        var tip = TooltipPainter.Measure(look, "Saves a copy under a new name");
        TooltipPainter.Draw(pass, look, new(x + width + look.Metrics.Margin + look.Metrics.Margin, y + rowHeight, tip.Width, tip.Height), "Saves a copy under a new name");
        SurfacePainter.Group(pass, look, new(x + width + look.Metrics.Margin + look.Metrics.Margin, y + rowHeight + rowHeight + look.Metrics.Margin, tip.Width, rowHeight + rowHeight));
    }
}
