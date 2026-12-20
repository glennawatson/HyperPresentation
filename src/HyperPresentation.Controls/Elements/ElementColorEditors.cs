// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Runtime.CompilerServices;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Core.Rendering;
using HyperPresentation.Windowing.Rendering;
using HyperPresentation.Windowing.Windows;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Elements;

/// <summary>Measures, places, draws and drives the area, bars and swatch of a <see cref="ColorEditor"/>.</summary>
public static class ElementColorEditors
{
    /// <summary>How many control heights tall the area is asked to be.</summary>
    private const int SquareControls = 6;

    /// <summary>How many of the narrowest button's widths the editor is asked to be.</summary>
    private const int WidthInButtons = 3;

    /// <summary>The rows of the editor without an alpha bar: the area, the bar, and the swatch with the hex field.</summary>
    private const int BaseRows = 3;

    /// <summary>The share of a range an arrow key moves a handle by.</summary>
    private const float FineStep = 0.01F;

    /// <summary>The share of a range an arrow key moves a handle by with Shift held.</summary>
    private const float CoarseStep = 0.1F;

    /// <summary>The degrees of a full turn of the hue.</summary>
    private const float FullTurn = 360;

    /// <summary>The largest level of one channel, and the largest alpha.</summary>
    private const float ChannelMax = 255;

    /// <summary>The percent of a full share.</summary>
    private const float Percent = 100;

    /// <summary>The lightness at which a colour is its pure hue, with white above it and black below.</summary>
    private const double HalfLight = 0.5;

    /// <summary>The number of halves in a whole.</summary>
    private const double Two = 2;

    /// <summary>The longest side of a gradient's surface in pixels; a bigger editor does not draw past it.</summary>
    private const int LargestSide = 4096;

    /// <summary>The bits that hold a colour's red, green and blue.</summary>
    private const uint ColorBits = 0x00FFFFFF;

    /// <summary>The bits that hold a colour's red and green.</summary>
    private const uint RedGreenBits = 0x00FFFF00;

    /// <summary>The colour laid over a wheel to darken it.</summary>
    private const uint Shade = 0xFF000000;

    /// <summary>The colour laid over a wheel to lighten it.</summary>
    private const uint Tint = 0xFFFFFFFF;

    /// <summary>Measures an editor: an area on top of its bar, and a swatch beside the hex field.</summary>
    /// <param name="look">The look.</param>
    /// <param name="editor">The editor.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, ColorEditor editor)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(editor);
        var edge = ElementLayout.PaddingOf(look, editor);
        return new(
            (look.Metrics.ButtonMinWidth * WidthInButtons) + edge + edge,
            (look.Metrics.ControlHeight * SquareControls) + FixedHeight(look, editor) + edge + edge);
    }

    /// <summary>Places an editor's parts: the area takes the room the bars and the hex row leave.</summary>
    /// <param name="look">The look.</param>
    /// <param name="editor">The editor.</param>
    /// <param name="bounds">The editor's box.</param>
    public static void Arrange(ControlLook look, ColorEditor editor, in LayoutRect bounds)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(editor);
        var content = ElementLayout.ContentOf(look, editor, bounds);
        var spacing = ElementLayout.SpacingOf(look, editor);
        var bar = SliderPainter.Measure(look).Height;
        var row = RowHeight(look, editor);
        var square = Math.Max(0, content.Height - FixedHeight(look, editor));
        var y = content.Y;
        ElementLayout.Arrange(look, editor.Square, new(content.X, y, content.Width, square));
        y += square + spacing;
        ElementLayout.Arrange(look, editor.Bar, new(content.X, y, content.Width, bar));
        y += bar + spacing;
        if (editor.ShowAlpha)
        {
            ElementLayout.Arrange(look, editor.AlphaBar, new(content.X, y, content.Width, bar));
            y += bar + spacing;
        }
        else
        {
            editor.AlphaBar.ElementState.Bounds = default;
        }

        ElementLayout.Arrange(look, editor.Preview, new(content.X, y, row, row));
        var field = new LayoutRect(content.X + row + spacing, y, Math.Max(0, content.Width - row - spacing), row);
        _ = ElementLayout.Measure(look, editor.HexField);
        ElementLayout.Arrange(look, editor.HexField, field);
    }

    /// <summary>Writes the values of an editor's area, bars and swatch into the names screen readers speak.</summary>
    /// <param name="editor">The editor.</param>
    public static void Describe(ColorEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        var plane = ColorModels.PlaneOf(editor);
        var inverse = CultureInfo.CurrentCulture;
        var wheel = ColorModels.IsWheel(editor);
        var rgb = editor.Model == ColorModel.Rgb;
        var word = ColorModels.LevelWord(editor.Model);
        var title = ColorModels.LevelTitle(editor.Model);
        var hue = Whole(plane.Bar * FullTurn);
        var level = Whole(plane.Up * Percent);
        var saturation = Whole(plane.Across * Percent);
        var red = Whole(plane.Across * ChannelMax);
        var green = Whole(plane.Up * ChannelMax);
        var blue = Whole(plane.Bar * ChannelMax);
        editor.Square.Label = (wheel, rgb) switch
        {
            (true, _) => string.Create(inverse, $"Hue {hue} degrees, saturation {saturation}%"),
            (_, true) => string.Create(inverse, $"Red {red}, green {green}"),
            _ => string.Create(inverse, $"Saturation {saturation}%, {word} {level}%"),
        };
        editor.Bar.Label = (wheel, rgb) switch
        {
            (true, _) => string.Create(inverse, $"{title} {level}%"),
            (_, true) => string.Create(inverse, $"Blue {blue}"),
            _ => string.Create(inverse, $"Hue {hue} degrees"),
        };
        editor.AlphaBar.Label = string.Create(inverse, $"Alpha {Whole(editor.Alpha / ChannelMax * Percent)}%");
        editor.Preview.Label = $"Colour {ElementColors.Hex(editor.Color, editor.ShowAlpha)}";
    }

    /// <summary>Draws one part of an editor.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="content">The part's content.</param>
    /// <param name="frame">Where and when the part is drawn.</param>
    public static void Draw(IFramePass pass, ColorEditorContent content, in CanvasFrame frame)
    {
        ArgumentNullException.ThrowIfNull(pass);
        ArgumentNullException.ThrowIfNull(content);
        switch (content.Part)
        {
            case ColorEditorPart.Square:
            {
                DrawArea(pass, content, frame);
                break;
            }

            case ColorEditorPart.Bar:
            {
                DrawBarPart(pass, content, frame);
                break;
            }

            case ColorEditorPart.AlphaBar:
            {
                var look = frame.Look;
                var editor = content.Editor;
                var rgb = editor.Color & ColorBits;
                var surface = BarSurface(look, content, frame.Bounds, rgb, rgb, static (RenderTarget target, in uint color) =>
                {
                    ColorRasters.AlphaBar(target, color);
                    return true;
                });
                DrawBar(pass, look, frame.Bounds, surface, editor.Alpha / ChannelMax, editor.Color | ColorMath.Opaque, look.Palette.View.AlternateBackground);
                break;
            }

            default:
            {
                DrawPreview(pass, frame.Look, frame.Bounds, content.Editor.Color);
                break;
            }
        }
    }

    /// <summary>Nudges a part's handle with an arrow key.</summary>
    /// <param name="content">The part's content.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the part used the key.</returns>
    public static bool KeyDown(ColorEditorContent content, in KeyInput key) => HostOf(content) is not null && Nudge(content, key.Key, key.Held);

    /// <summary>Moves a part's handle to a press and holds it.</summary>
    /// <param name="content">The part's content.</param>
    /// <param name="pointer">The pointer.</param>
    /// <param name="bounds">The part's box.</param>
    /// <returns><see langword="true"/> when the part used the press.</returns>
    public static bool PointerDown(ColorEditorContent content, in PointerInput pointer, in LayoutRect bounds)
    {
        if (HostOf(content) is not { } host || (pointer.Buttons & PointerButtons.Left) == 0 || !bounds.Contains(pointer.X, pointer.Y))
        {
            return false;
        }

        content.IsDragging = true;
        Place(host.Look, content, pointer.X, pointer.Y, bounds);
        return true;
    }

    /// <summary>Moves a held handle with the pointer.</summary>
    /// <param name="content">The part's content.</param>
    /// <param name="pointer">The pointer.</param>
    /// <param name="bounds">The part's box.</param>
    /// <returns><see langword="true"/> when the part was held.</returns>
    public static bool PointerMoved(ColorEditorContent content, in PointerInput pointer, in LayoutRect bounds)
    {
        if (HostOf(content) is not { } host || !content.IsDragging)
        {
            return false;
        }

        Place(host.Look, content, pointer.X, pointer.Y, bounds);
        return true;
    }

    /// <summary>Lets a held handle go.</summary>
    /// <param name="content">The part's content.</param>
    /// <returns><see langword="true"/> when the part was held.</returns>
    public static bool Release(ColorEditorContent content)
    {
        if (HostOf(content) is null || !content.IsDragging)
        {
            return false;
        }

        content.IsDragging = false;
        content.Editor.Refresh();
        return true;
    }

    /// <summary>Gets how far along a run a point is, kept to where a handle's centre can go.</summary>
    /// <param name="position">The point.</param>
    /// <param name="start">Where the run starts.</param>
    /// <param name="length">The run's length.</param>
    /// <param name="handle">The handle's side, which keeps the handle inside the run.</param>
    /// <returns>The share, from 0 to 1.</returns>
    public static double Fraction(double position, double start, double length, double handle)
    {
        var travel = length - handle;
        return travel <= 0 ? 0 : Math.Clamp((position - start - (handle * Painting.Ink.Half)) / travel, 0, 1);
    }

    /// <summary>Gets the host of a part that takes input.</summary>
    /// <param name="content">The part's content.</param>
    /// <returns>The host, or <see langword="null"/> for the preview and for a part in no window.</returns>
    private static ElementHost? HostOf(ColorEditorContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return content.Part == ColorEditorPart.Preview ? null : ElementChanges.Owner(content.Editor);
    }

    /// <summary>Gets the height of everything but the area: the bars, the hex row and the space between rows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="editor">The editor.</param>
    /// <returns>The height.</returns>
    private static double FixedHeight(ControlLook look, ColorEditor editor)
    {
        var alpha = editor.ShowAlpha ? 1 : 0;
        var bars = 1 + alpha;
        var gaps = BaseRows - 1 + alpha;
        return (bars * SliderPainter.Measure(look).Height) + RowHeight(look, editor) + (gaps * ElementLayout.SpacingOf(look, editor));
    }

    /// <summary>Gets the height of the row of the swatch and the hex field.</summary>
    /// <param name="look">The look.</param>
    /// <param name="editor">The editor.</param>
    /// <returns>The height.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double RowHeight(ControlLook look, ColorEditor editor) =>
        Math.Max(look.Metrics.ControlHeight, ElementLayout.Measure(look, editor.HexField).Height);

    /// <summary>Rounds a number to a whole one for speaking.</summary>
    /// <param name="value">The number.</param>
    /// <returns>The whole number.</returns>
    private static int Whole(float value) => (int)Math.Round(value);

    /// <summary>Draws the area: a wheel, or a square of the model's two shares.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="content">The area's content.</param>
    /// <param name="frame">Where and when it is drawn.</param>
    private static void DrawArea(IFramePass pass, ColorEditorContent content, in CanvasFrame frame)
    {
        if (ColorModels.IsWheel(content.Editor))
        {
            DrawWheel(pass, content, frame);
            return;
        }

        var look = frame.Look;
        var bounds = frame.Bounds;
        var width = (int)Math.Min(Math.Floor(bounds.Width), LargestSide);
        var height = (int)Math.Min(Math.Floor(bounds.Height), LargestSide);
        if (width <= 0 || height <= 0)
        {
            return;
        }

        var editor = content.Editor;
        var plane = ColorModels.PlaneOf(editor);
        var surface = AreaSurface(look, content, width, height, plane);
        pass.DrawSurface(surface, new(bounds.X, bounds.Y, width, height), false);
        ContrastFrames.Frame(pass, look, bounds, 0);
        var size = look.Metrics.HandleSize;
        var handle = new LayoutRect(
            Math.Round(bounds.X + ((bounds.Width - size) * plane.Across)),
            Math.Round(bounds.Y + ((bounds.Height - size) * (1 - plane.Up))),
            size,
            size);
        ContrastFrames.Handle(pass, look, handle, editor.Color | ColorMath.Opaque);
    }

    /// <summary>Gets the surface of a square area: the plane of red and green at a blue, or the saturation and value or lightness of a hue.</summary>
    /// <param name="look">The look.</param>
    /// <param name="content">The area's content.</param>
    /// <param name="width">The surface's width.</param>
    /// <param name="height">The surface's height.</param>
    /// <param name="plane">The colour's shares.</param>
    /// <returns>The surface.</returns>
    private static IRenderSurface AreaSurface(ControlLook look, ColorEditorContent content, int width, int height, ColorPlane plane)
    {
        var editor = content.Editor;
        var surfaces = look.Shapes.Surfaces;
        if (editor.Model == ColorModel.Rgb)
        {
            var blue = (uint)Whole(plane.Bar * ChannelMax);
            return content.Surface.Get(surfaces, width, height, blue, blue, static (RenderTarget target, in uint level) =>
            {
                ColorRasters.RgbPlane(target, level);
                return true;
            });
        }

        var key = BitConverter.SingleToUInt32Bits(editor.Hsv.Hue);
        var fill = new SquareFill(editor.Hsv.Hue, editor.Model);
        return content.Surface.Get(surfaces, width, height, key, fill, static (RenderTarget target, in SquareFill state) =>
        {
            ColorRasters.Square(target, state.Hue, state.Model);
            return true;
        });
    }

    /// <summary>Draws the colour wheel at the level of the bar, with its rim and its handle.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="content">The wheel's content.</param>
    /// <param name="frame">Where and when it is drawn.</param>
    private static void DrawWheel(IFramePass pass, ColorEditorContent content, in CanvasFrame frame)
    {
        var look = frame.Look;
        var size = look.Metrics.HandleSize;
        var wheel = ColorWheel.Of(frame.Bounds, size);
        if (wheel.Diameter <= 0 || wheel.Diameter > LargestSide)
        {
            return;
        }

        var editor = content.Editor;
        var plane = ColorModels.PlaneOf(editor);
        var surface = content.Surface.Get(look.Shapes.Surfaces, wheel.Diameter, wheel.Diameter, (uint)editor.Model, editor.Model, static (RenderTarget target, in ColorModel model) =>
        {
            ColorRasters.Wheel(target, model);
            return true;
        });
        var box = wheel.Box();
        pass.DrawSurface(surface, box, false);
        var radius = wheel.Diameter >> 1;
        var dim = editor.Model == ColorModel.Hsl ? Math.Abs((plane.Up * Two) - 1) : 1 - plane.Up;
        var overlay = editor.Model == ColorModel.Hsl && plane.Up > HalfLight ? Tint : Shade;
        if (dim > 0)
        {
            ShapePainter.Fill(pass, look.Shapes, box, radius, ColorMath.WithAlpha(overlay, dim));
        }

        ContrastFrames.Frame(pass, look, box, radius);
        ContrastFrames.Handle(pass, look, wheel.HandleBox(plane.Bar, plane.Across, size), editor.Color | ColorMath.Opaque);
    }

    /// <summary>Draws the bar of the third share: the hue, the value or lightness of a wheel, or the blue.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="content">The bar's content.</param>
    /// <param name="frame">Where and when it is drawn.</param>
    private static void DrawBarPart(IFramePass pass, ColorEditorContent content, in CanvasFrame frame)
    {
        var look = frame.Look;
        var editor = content.Editor;
        var plane = ColorModels.PlaneOf(editor);
        IRenderSurface? surface;
        double fraction;
        uint handleColor;
        if (ColorModels.IsWheel(editor))
        {
            var full = ColorModels.FullColor(editor);
            var fill = new LevelFill(full, editor.Model);
            surface = BarSurface(look, content, frame.Bounds, full, fill, static (RenderTarget target, in LevelFill fill) =>
            {
                ColorRasters.LevelBar(target, fill.Rgb, fill.Model);
                return true;
            });
            fraction = plane.Up;
            handleColor = editor.Color | ColorMath.Opaque;
        }
        else if (editor.Model == ColorModel.Rgb)
        {
            var kept = editor.Color & RedGreenBits;
            surface = BarSurface(look, content, frame.Bounds, kept, kept, static (RenderTarget target, in uint rgb) =>
            {
                ColorRasters.BlueBar(target, rgb);
                return true;
            });
            fraction = plane.Bar;
            handleColor = editor.Color | ColorMath.Opaque;
        }
        else
        {
            surface = BarSurface(look, content, frame.Bounds, 0, default(RxVoid), static (RenderTarget target, in RxVoid _) =>
            {
                ColorRasters.HueBar(target);
                return true;
            });
            fraction = plane.Bar;
            handleColor = HsvColors.ToPure(editor.Hsv.Hue);
        }

        DrawBar(pass, look, frame.Bounds, surface, fraction, handleColor, 0);
    }

    /// <summary>Gets the surface of a bar's gradient.</summary>
    /// <typeparam name="TState">What fills the surface.</typeparam>
    /// <param name="look">The look.</param>
    /// <param name="content">The bar's content.</param>
    /// <param name="bounds">The bar's box.</param>
    /// <param name="key">What the gradient shows.</param>
    /// <param name="state">The state handed to the writer.</param>
    /// <param name="writer">Fills the surface.</param>
    /// <returns>The surface, or <see langword="null"/> when the bar has no room.</returns>
    private static IRenderSurface? BarSurface<TState>(ControlLook look, ColorEditorContent content, in LayoutRect bounds, uint key, in TState state, SurfaceWriter<TState> writer)
    {
        var width = (int)Math.Min(Math.Floor(bounds.Width), LargestSide);
        var height = (int)Math.Min(Math.Floor(GrooveOf(look, bounds).Height), LargestSide);
        return width <= 0 || height <= 0 ? null : content.Surface.Get(look.Shapes.Surfaces, width, height, key, state, writer);
    }

    /// <summary>Draws a bar: a backdrop, its gradient, its frame and a handle in the colour it points at.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar's box.</param>
    /// <param name="surface">The gradient, or <see langword="null"/> when there is no room.</param>
    /// <param name="fraction">Where the handle is, from 0 to 1.</param>
    /// <param name="handleColor">The colour the handle is filled with.</param>
    /// <param name="backdrop">The colour behind the gradient, or 0 for none.</param>
    private static void DrawBar(IFramePass pass, ControlLook look, in LayoutRect bounds, IRenderSurface? surface, double fraction, uint handleColor, uint backdrop)
    {
        var groove = GrooveOf(look, bounds);
        if (surface is not null)
        {
            if (backdrop != 0)
            {
                pass.FillRect(groove, backdrop);
            }

            pass.DrawSurface(surface, new(groove.X, groove.Y, surface.Width, surface.Height), false);
        }

        ContrastFrames.Frame(pass, look, groove, 0);
        ContrastFrames.Handle(pass, look, SliderPainter.HandleBounds(look, bounds, fraction), handleColor);
    }

    /// <summary>Gets the strip of a bar the gradient fills: twice a slider's groove, in the middle of the bar.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The bar's box.</param>
    /// <returns>The strip.</returns>
    private static LayoutRect GrooveOf(ControlLook look, in LayoutRect bounds)
    {
        var thickness = look.Metrics.GrooveThickness + look.Metrics.GrooveThickness;
        return new(bounds.X, Math.Round(bounds.Y + ((bounds.Height - thickness) * Painting.Ink.Half)), bounds.Width, thickness);
    }

    /// <summary>Draws the swatch of the colour over a backdrop, so a colour with alpha shows how see-through it is.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The swatch's box.</param>
    /// <param name="color">The colour as ARGB.</param>
    private static void DrawPreview(IFramePass pass, ControlLook look, in LayoutRect bounds, uint color)
    {
        var inner = bounds.Inflate(-look.Metrics.Line, -look.Metrics.Line);
        ShapePainter.Box(pass, look.Shapes, bounds, look.Metrics.Radius, look.Palette.View.AlternateBackground, Shades.Separator(look.Palette.Window), look.Metrics.Line);
        ShapePainter.Fill(pass, look.Shapes, inner, look.Metrics.SmallRadius, color);
    }

    /// <summary>Moves a part's handle to a point.</summary>
    /// <param name="look">The look.</param>
    /// <param name="content">The part's content.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <param name="bounds">The part's box.</param>
    private static void Place(ControlLook look, ColorEditorContent content, double x, double y, in LayoutRect bounds)
    {
        var editor = content.Editor;
        var plane = ColorModels.PlaneOf(editor);
        var handle = look.Metrics.HandleSize;
        switch (content.Part)
        {
            case ColorEditorPart.Square when ColorModels.IsWheel(editor):
            {
                var wheel = ColorWheel.Of(bounds, handle);
                ColorModels.Apply(editor, plane with { Bar = (float)wheel.HueAt(x, y), Across = (float)wheel.SaturationAt(x, y) });
                break;
            }

            case ColorEditorPart.Square:
            {
                ColorModels.Apply(editor, plane with { Across = (float)Fraction(x, bounds.X, bounds.Width, handle), Up = 1 - (float)Fraction(y, bounds.Y, bounds.Height, handle) });
                break;
            }

            case ColorEditorPart.Bar:
            {
                var along = (float)Fraction(x, bounds.X, bounds.Width, handle);
                ColorModels.Apply(editor, ColorModels.IsWheel(editor) ? plane with { Up = along } : plane with { Bar = along });
                break;
            }

            default:
            {
                ColorModels.ApplyAlpha(editor, (int)Math.Round(Fraction(x, bounds.X, bounds.Width, handle) * ChannelMax));
                break;
            }
        }

        editor.RefreshHex();
    }

    /// <summary>Moves a part's handle by an arrow key: Left and Right across, Up and Down up and down; a bar takes any of the four.</summary>
    /// <param name="content">The part's content.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool Nudge(ColorEditorContent content, Key key, KeyModifiers held) =>
        content.Part is ColorEditorPart.Square ? NudgeArea(content, key, held) : NudgeBar(content, key, held);

    /// <summary>Moves a bar's handle as a slider's is moved: arrows by a step, Page Up and Page Down by ten steps, Home and End to the ends.</summary>
    /// <param name="content">The bar's content.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool NudgeBar(ColorEditorContent content, Key key, KeyModifiers held)
    {
        var editor = content.Editor;
        var step = (held & KeyModifiers.Shift) != 0 ? CoarseStep : FineStep;
        var isAlpha = content.Part == ColorEditorPart.AlphaBar;
        var plane = ColorModels.PlaneOf(editor);
        var current = ColorModels.IsWheel(editor) ? plane.Up : plane.Bar;
        if (isAlpha)
        {
            current = editor.Alpha / ChannelMax;
        }

        float? next = key switch
        {
            Key.Right or Key.Up => current + step,
            Key.Left or Key.Down => current - step,
            Key.PageUp => current + CoarseStep,
            Key.PageDown => current - CoarseStep,
            Key.Home => 0,
            Key.End => 1,
            _ => null,
        };
        if (next is not { } share)
        {
            return false;
        }

        if (isAlpha)
        {
            ColorModels.ApplyAlpha(editor, (int)Math.Round(Math.Clamp(share, 0, 1) * ChannelMax));
        }
        else
        {
            ColorModels.Apply(editor, ColorModels.IsWheel(editor) ? plane with { Up = share } : plane with { Bar = share });
        }

        editor.Refresh();
        return true;
    }

    /// <summary>Moves the handle of the area by an arrow key: Left and Right across, Up and Down up and down.</summary>
    /// <param name="content">The area's content.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    private static bool NudgeArea(ColorEditorContent content, Key key, KeyModifiers held)
    {
        var across = key switch
        {
            Key.Left => -1,
            Key.Right => 1,
            _ => 0,
        };
        var up = key switch
        {
            Key.Up => 1,
            Key.Down => -1,
            _ => 0,
        };
        if (across == 0 && up == 0)
        {
            return false;
        }

        var editor = content.Editor;
        var step = (held & KeyModifiers.Shift) != 0 ? CoarseStep : FineStep;
        var plane = ColorModels.PlaneOf(editor);
        ColorModels.Apply(
            editor,
            ColorModels.IsWheel(editor)
                ? plane with { Bar = Wrap(plane.Bar + (across * step)), Across = plane.Across + (up * step) }
                : plane with { Across = plane.Across + (across * step), Up = plane.Up + (up * step) });
        editor.Refresh();
        return true;
    }

    /// <summary>Takes a share of a turn round to between 0 and 1, so the hue goes on round a wheel.</summary>
    /// <param name="share">The share.</param>
    /// <returns>The share within a turn.</returns>
    private static float Wrap(float share) => (share % 1) + (share % 1 < 0 ? 1 : 0);
}
