// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperCodecs.Imaging;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks the colour editor, its popover and the custom swatch keep the contrast of the high contrast schemes, from the palette and from painted pixels.</summary>
public sealed class HighContrastColorTests
{
    /// <summary>The contrast a part of a control keeps against what is next to it (WCAG 1.4.11).</summary>
    private const double PartContrast = 3;

    /// <summary>The contrast text keeps against its background.</summary>
    private const double TextContrast = 7;

    /// <summary>The width of the frame.</summary>
    private const int FrameWidth = 400;

    /// <summary>The height of the frame.</summary>
    private const int FrameHeight = 600;

    /// <summary>The columns of the picker.</summary>
    private const int PickerColumns = 3;

    /// <summary>The colour the editor holds.</summary>
    private const uint Held = 0xFF3D6FB6;

    /// <summary>The share of a handle's width at which its ring is sampled.</summary>
    private const double Middle = 0.5;

    /// <summary>The space round the tree, so a pixel outside a part is inside the frame.</summary>
    private const double Margin = 20;

    /// <summary>The degrees of a full turn of the hue.</summary>
    private const double FullTurn = 360;

    /// <summary>The number of rows under the top of a handle that hold its two rings.</summary>
    private const int RingRows = 6;

    /// <summary>The share of the swatch cell, from its left, that holds its outline but not its plus.</summary>
    private const int OutlineThird = 3;

    /// <summary>Verifies the sets of the high contrast schemes keep 7:1 for text and 3:1 for frames, outlines and grooves, which every control draws from.</summary>
    /// <param name="theme">The theme.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ThemeKind.HighContrast)]
    [Arguments(ThemeKind.HighContrastDark)]
    public async Task Palette_Roles_KeepTheirContrast(ThemeKind theme)
    {
        var palette = Themes.For(theme);
        ColorSet[] sets = [palette.Window, palette.Button, palette.View, palette.Selection, palette.Tooltip, palette.Header, palette.Complementary];
        var worstText = sets.Min(static set => ColorMath.Contrast(set.Foreground, set.Background));
        var worstFrame = sets.Min(static set => ColorMath.Contrast(Shades.Separator(set), set.Background));
        var worstGroove = sets.Min(static set => ColorMath.Contrast(Shades.Groove(set), set.Background));
        var worstDrawn = sets.Min(static set => ColorMath.Contrast(set.Foreground, set.Background));

        using (Assert.Multiple())
        {
            await Assert.That(palette.IsHighContrast).IsTrue();
            await Assert.That(worstText).IsGreaterThanOrEqualTo(TextContrast);
            await Assert.That(worstFrame).IsGreaterThanOrEqualTo(PartContrast);
            await Assert.That(worstGroove).IsGreaterThanOrEqualTo(PartContrast);
            await Assert.That(worstDrawn).IsGreaterThanOrEqualTo(PartContrast);
        }
    }

    /// <summary>Verifies the outlines of buttons and fields, drawn by every control, keep 3:1 against their fill.</summary>
    /// <param name="theme">The theme.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ThemeKind.HighContrast)]
    [Arguments(ThemeKind.HighContrastDark)]
    public async Task Outlines_OfButtonsAndFields_KeepTheirContrast(ThemeKind theme)
    {
        using var rig = new HighContrastRig(theme, new Column());
        var look = rig.Host.Look;
        var button = Shades.Button(look, ControlState.None);
        var field = Shades.View(look, ControlState.None);

        using (Assert.Multiple())
        {
            await Assert.That(ColorMath.Contrast(button.Outline, button.Fill)).IsGreaterThanOrEqualTo(PartContrast);
            await Assert.That(ColorMath.Contrast(field.Outline, field.Fill)).IsGreaterThanOrEqualTo(PartContrast);
        }
    }

    /// <summary>Verifies a normal scheme keeps its soft frames, so only a high contrast scheme changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Frames_OfANormalScheme_StaySoft()
    {
        var set = SoftPalettes.Light.Window;

        using (Assert.Multiple())
        {
            await Assert.That(SoftPalettes.Light.IsHighContrast).IsFalse();
            await Assert.That(Shades.Separator(set)).IsNotEqualTo(set.Foreground);
        }
    }

    /// <summary>Verifies the frames of the area and of the bars show against the window, and have an inner line that shows against the gradient.</summary>
    /// <param name="theme">The theme.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ThemeKind.HighContrast)]
    [Arguments(ThemeKind.HighContrastDark)]
    public async Task Paint_Frames_StandOutFromTheWindowAndTheGradient(ThemeKind theme)
    {
        var editor = new ColorEditor { ShowAlpha = true };
        editor.Choose(Held);
        var column = new Column { Padding = Margin };
        column.Add(editor);
        using var rig = new HighContrastRig(theme, column);
        var window = rig.Host.Look.Palette.Window;
        var area = editor.Square.Bounds;
        var bar = editor.Bar.Bounds;
        var row = (int)WindowPoint.MiddleOf(area).Y;
        var barRow = (int)WindowPoint.MiddleOf(bar).Y;

        var outside = rig.Frame.Pixel((int)area.X - 1, row);
        var outer = rig.Frame.Pixel((int)area.X, row);
        var inner = rig.Frame.Pixel((int)area.X + 1, row);
        var barOuter = rig.Frame.Pixel((int)bar.X, barRow);
        var barInner = rig.Frame.Pixel((int)bar.X + 1, barRow);

        using (Assert.Multiple())
        {
            await Assert.That(outer).IsEqualTo(window.Foreground);
            await Assert.That(inner).IsEqualTo(window.Background);
            await Assert.That(ColorMath.Contrast(outer, outside)).IsGreaterThanOrEqualTo(PartContrast);
            await Assert.That(ColorMath.Contrast(outer, inner)).IsGreaterThanOrEqualTo(PartContrast);
            await Assert.That(barOuter).IsEqualTo(window.Foreground);
            await Assert.That(ColorMath.Contrast(barOuter, barInner)).IsGreaterThanOrEqualTo(PartContrast);
        }
    }

    /// <summary>Verifies a handle is ringed in the text colour and the background colour, which stand out from each other whatever colour is under it.</summary>
    /// <param name="theme">The theme.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ThemeKind.HighContrast)]
    [Arguments(ThemeKind.HighContrastDark)]
    public async Task Paint_Handle_HasTwoRingsThatStandOutFromEachOther(ThemeKind theme)
    {
        var editor = new ColorEditor();
        editor.Choose(Held);
        var column = new Column();
        column.Add(editor);
        using var rig = new HighContrastRig(theme, column);
        var window = rig.Host.Look.Palette.Window;
        var handle = SliderPainter.HandleBounds(rig.Host.Look, editor.Bar.Bounds, editor.Hsv.Hue / FullTurn);
        var x = (int)(handle.X + (handle.Width * Middle));
        var seen = new List<uint>();
        for (var y = (int)handle.Y; y < (int)handle.Y + RingRows; y++)
        {
            seen.Add(rig.Frame.Pixel(x, y));
        }

        using (Assert.Multiple())
        {
            await Assert.That(seen).Contains(window.Foreground);
            await Assert.That(seen).Contains(window.Background);
            await Assert.That(ColorMath.Contrast(window.Foreground, window.Background)).IsGreaterThanOrEqualTo(PartContrast);
        }
    }

    /// <summary>Verifies the hex field's text reads at 7:1 against the field.</summary>
    /// <param name="theme">The theme.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ThemeKind.HighContrast)]
    [Arguments(ThemeKind.HighContrastDark)]
    public async Task Paint_HexText_ReadsAtTextContrast(ThemeKind theme)
    {
        var editor = new ColorEditor();
        var column = new Column();
        column.Add(editor);
        using var rig = new HighContrastRig(theme, column);
        var view = rig.Host.Look.Palette.View;
        var field = editor.HexField.Bounds;
        var found = false;
        for (var y = (int)field.Y; y < (int)field.Bottom && !found; y++)
        {
            for (var x = (int)field.X; x < (int)field.Right && !found; x++)
            {
                found = rig.Frame.Pixel(x, y) == view.Foreground;
            }
        }

        using (Assert.Multiple())
        {
            await Assert.That(found).IsTrue();
            await Assert.That(ColorMath.Contrast(view.Foreground, view.Background)).IsGreaterThanOrEqualTo(TextContrast);
        }
    }

    /// <summary>Verifies the popover that holds the editor, and the custom swatch, have frames that show against the window.</summary>
    /// <param name="theme">The theme.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ThemeKind.HighContrast)]
    [Arguments(ThemeKind.HighContrastDark)]
    public async Task Paint_PopoverAndCustomSwatch_StandOutFromTheWindow(ThemeKind theme)
    {
        var picker = new ColorPicker { AllowCustom = true, Columns = PickerColumns };
        var column = new Column();
        column.Add(picker);
        using var rig = new HighContrastRig(theme, column);
        var window = rig.Host.Look.Palette.Window;
        ElementColors.OpenCustom(rig.Host, picker);
        rig.Paint();
        var popover = picker.CustomPopover!.Bounds;
        var row = (int)WindowPoint.MiddleOf(popover).Y;
        var edge = rig.Frame.Pixel((int)popover.X, row);
        var outside = rig.Frame.Pixel((int)popover.X - 1, row);
        var cell = SwatchPainter.Bounds(rig.Host.Look, picker.Bounds, picker.Colors.Count, picker.Columns);
        var outline = false;
        for (var x = (int)cell.X; x < (int)(cell.X + (cell.Width / OutlineThird)); x++)
        {
            outline |= ColorMath.Contrast(rig.Frame.Pixel(x, (int)WindowPoint.MiddleOf(cell).Y), window.Background) >= PartContrast;
        }

        using (Assert.Multiple())
        {
            await Assert.That(ColorMath.Contrast(edge, outside)).IsGreaterThanOrEqualTo(PartContrast);
            await Assert.That(outline).IsTrue();
        }
    }
}
