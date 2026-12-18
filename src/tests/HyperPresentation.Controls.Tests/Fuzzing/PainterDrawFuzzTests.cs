// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Testing;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>Draws every painter into a frame with generated bounds, text, states, sizes and colours.</summary>
public sealed class PainterDrawFuzzTests
{
    /// <summary>The side of the frame, wide enough to leave room around a control for its shadow and ring.</summary>
    private const int FrameSide = 640;

    /// <summary>The nearest an edge of a generated control is to the frame's edge.</summary>
    private const int Margin = 64;

    /// <summary>The most a generated size is, for the painters that have no size of their own to draw at.</summary>
    private const int MostSize = 128;

    /// <summary>The most a control's start is moved from the margin.</summary>
    private const int MostShift = 32;

    /// <summary>The bytes of one pixel.</summary>
    private const int PixelBytes = 4;

    /// <summary>The bytes of one row of the frame.</summary>
    private const int Stride = FrameSide * PixelBytes;

    /// <summary>The number of defined glyphs after none.</summary>
    private const int MostGlyph = 12;

    /// <summary>The most rows, segments or characters a case is given.</summary>
    private const int MostCount = 6;

    /// <summary>The seconds a busy indicator is shown at, at most.</summary>
    private const int MostSeconds = 20;

    /// <summary>The largest meter or ring fraction past full.</summary>
    private const double FractionReach = 1.5;

    /// <summary>The number of rows or segments back from the count the hovered one is.</summary>
    private const int HoverBack = 2;

    /// <summary>The most characters of text a draw is given, so a control fits the frame at its own size.</summary>
    private const int MostText = 6;

    /// <summary>The colour glyphs and handles are drawn in, as 0xAARRGGBB.</summary>
    private const uint Ink = 0xFF336699;

    /// <summary>The number of rows a list is measured for.</summary>
    private const int ListRows = 3;

    /// <summary>The draws to check, each with how to measure the size the control is drawn at, or none to draw it in generated bounds.</summary>
    private static readonly DrawCase[] Cases =
    [
        new("Button with text", static (l, i) => ButtonPainter.Measure(l, i.Text), static r => ButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Text, r.State)),
        new("Button with glyph", static (l, _) => ButtonPainter.Measure(l, string.Empty, true), static r => ButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Glyph, r.State)),
        new("Button with glyph and text", static (l, i) => ButtonPainter.Measure(l, i.Text, true), static r => ButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Glyph, r.Text, r.State)),
        new("Button with face and text", static (l, i) => ButtonPainter.Measure(l, i.Text, true), static r => ButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Face, r.Text, r.State)),
        new("Button with face", static (l, _) => ButtonPainter.Measure(l, string.Empty, true), static r => ButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Face, r.State)),
        new("Glyph in a button", static r => ButtonPainter.GlyphIn(r.Pass, r.Look, r.Bounds, r.Glyph, Ink)),
        new("Face in a button", static r => ButtonPainter.GlyphIn(r.Pass, r.Look, r.Bounds, r.Face, Ink)),
        new("Check box", static (l, i) => CheckPainter.Measure(l, i.Text), static r => CheckPainter.CheckBox(r.Pass, r.Look, r.Bounds, r.Text, r.State)),
        new("Radio button", static (l, i) => CheckPainter.Measure(l, i.Text), static r => CheckPainter.Radio(r.Pass, r.Look, r.Bounds, r.Text, r.State)),
        new("Switch track", static (l, i) => SwitchPainter.Measure(l, i.Text), static r => SwitchPainter.Draw(r.Pass, r.Look, r.Bounds, r.Text, r.Flag, r.State)),
        new("Combo box", static (l, i) => ComboBoxPainter.Measure(l, Labels.Width(l, i.Text, l.Body)), static r => ComboBoxPainter.Draw(r.Pass, r.Look, r.Bounds, r.Text, r.State)),
        new("Link text", static (l, i) => LinkPainter.Measure(l, i.Text), static r => LinkPainter.Draw(r.Pass, r.Look, r.Bounds, r.Text, r.State)),
        new("Expander header", static (l, i) => ExpanderPainter.Measure(l, i.Text), static r => ExpanderPainter.Draw(r.Pass, r.Look, r.Bounds, r.Text, r.Flag, r.State)),
        new("Divider line", static r => DividerPainter.Draw(r.Pass, r.Look, r.Bounds, r.State)),
        new("Stepper arrows", static (l, _) => new(StepperPainter.Width(l), l.Metrics.ControlHeight), static r => StepperPainter.Draw(r.Pass, r.Look, r.Bounds, r.State)),
        new("Busy indicator", static (l, _) => BusyPainter.Measure(l), static r => BusyPainter.Draw(r.Pass, r.Look, r.Bounds, r.Seconds)),
        new("Ring", static (l, _) => FeedbackPainter.MeasureRing(l), static r => FeedbackPainter.Ring(r.Pass, r.Look, r.Bounds, r.Fraction, r.State)),
        new("Meter bar", static (l, _) => FeedbackPainter.MeasureMeter(l), static r => FeedbackPainter.Meter(r.Pass, r.Look, r.Bounds, r.Fraction, r.Count, r.State)),
        new("Badge pill", static (l, i) => FeedbackPainter.MeasureBadge(l, i.Text), static r => FeedbackPainter.Badge(r.Pass, r.Look, r.Bounds, r.Text, r.Count)),
        new("Empty state with glyph", static (l, i) => FeedbackPainter.MeasureEmpty(l, i.Text, i.Text), static r => FeedbackPainter.Empty(r.Pass, r.Look, r.Bounds, r.Glyph, r.Text, r.Text)),
        new("Empty state with face", static (l, i) => FeedbackPainter.MeasureEmpty(l, i.Text, string.Empty), static r => FeedbackPainter.Empty(r.Pass, r.Look, r.Bounds, r.Face, r.Text, string.Empty)),
        new("Information bar", static (l, i) => InfoBarPainter.Measure(l, i.Text, i.Text, i.Flag), static r => InfoBarPainter.Draw(r.Pass, r.Look, r.Bounds, r.Count, r.Text, r.Text, r.Flag)),
        new("Menu button with glyph", static (l, i) => MenuButtonPainter.Measure(l, i.Text, true), static r => MenuButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Glyph, r.Text, r.Flag, r.State)),
        new("Menu button with face", static (l, i) => MenuButtonPainter.Measure(l, i.Text, true), static r => MenuButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Face, r.Text, r.Flag, r.State)),
        new(
            "Segments",
            static (l, i) => SegmentPainter.Measure(l, [i.Text, "b", string.Empty]),
            static r => SegmentPainter.Draw(r.Pass, r.Look, r.Bounds, [r.Text, "b", string.Empty], r.Count - 1, r.Count - HoverBack, r.State)),
        new("List", static (l, _) => ListPainter.Measure(l, ListRows), static r => ListPainter.Draw(r.Pass, r.Look, r.Bounds, r.List(), r.State, default)),
        new(
            "Clipped list",
            static (l, _) => ListPainter.Measure(l, ListRows),
            static r => ListPainter.Draw(r.Pass, r.Look, r.Bounds, r.List(), r.State, r.Bounds.Inflate(-1, -1))),
        new("Text field", static (l, i) => TextFieldPainter.Measure(l, i.Text.Length), static r => TextFieldPainter.Draw(r.Pass, r.Look, r.Bounds, r.Field(), r.State)),
        new(
            "Clipped text field",
            static (l, i) => TextFieldPainter.Measure(l, i.Text.Length),
            static r => TextFieldPainter.Draw(r.Pass, r.Look, r.Bounds, r.Field(), r.State, r.Bounds.Inflate(-1, -1))),
        new("Tool button with text", static (l, i) => ToolButtonPainter.Measure(l, i.Text), static r => ToolButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Text, r.State)),
        new("Tool button with glyph", static (l, _) => ToolButtonPainter.Measure(l, string.Empty, true), static r => ToolButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Glyph, r.State)),
        new("Tool button with glyph and text", static (l, i) => ToolButtonPainter.Measure(l, i.Text, true), static r => ToolButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Glyph, r.Text, r.State)),
        new(
            "Tool button element",
            static (l, i) => ToolButtonPainter.Measure(l, i.Flag ? i.Text : string.Empty, i.Glyph != GlyphKind.None),
            static r => r.DrawToolButton()),
        new("Contrast frame", static r => ContrastFrames.Frame(r.Pass, r.Look, r.Bounds, r.Count)),
        new("Contrast handle", static r => ContrastFrames.Handle(r.Pass, r.Look, r.Bounds, Ink)),
        new("Tooltip bubble", static (l, i) => TooltipPainter.Measure(l, i.Text), static r => TooltipPainter.Draw(r.Pass, r.Look, r.Bounds, r.Text)),
    ];

    /// <summary>The painters that take a glyph on its own and as a button face.</summary>
    private static readonly FacePair[] Pairs =
    [
        new(
            "Button with text",
            static r => ButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Glyph, r.Text, r.State),
            static r => ButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Face, r.Text, r.State)),
        new(
            "Button without text",
            static r => ButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Glyph, r.State),
            static r => ButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Face, r.State)),
        new(
            "Glyph in a button",
            static r => ButtonPainter.GlyphIn(r.Pass, r.Look, r.Bounds, r.Glyph, Ink),
            static r => ButtonPainter.GlyphIn(r.Pass, r.Look, r.Bounds, r.Face, Ink)),
        new(
            "Menu button",
            static r => MenuButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Glyph, r.Text, r.Flag, r.State),
            static r => MenuButtonPainter.Draw(r.Pass, r.Look, r.Bounds, r.Face, r.Text, r.Flag, r.State)),
        new(
            "Empty state",
            static r => FeedbackPainter.Empty(r.Pass, r.Look, r.Bounds, r.Glyph, r.Text, r.Text),
            static r => FeedbackPainter.Empty(r.Pass, r.Look, r.Bounds, r.Face, r.Text, r.Text)),
    ];

    /// <summary>Gets the glyphs a control can show, with none.</summary>
    private static Gen<GlyphKind> Glyphs => Gen.Int[(int)GlyphKind.None, MostGlyph].Select(static number => (GlyphKind)number);

    /// <summary>Gets short text, mixing hostile fragments with random strings.</summary>
    private static Gen<string> ShortText => Gen.Select(
        FuzzValues.Text,
        Gen.Int[0, MostText],
        static (text, length) => (text ?? string.Empty)[..Math.Min(length, text?.Length ?? 0)]);

    /// <summary>Gets bounds inside the frame's middle, with room for rings and shadows on every side.</summary>
    private static Gen<LayoutRect> Inside => Gen.Select(
        Gen.Int[Margin, Margin + MostShift],
        Gen.Int[Margin, Margin + MostShift],
        Gen.Int[0, MostSize],
        Gen.Int[0, MostSize],
        static (x, y, width, height) => new LayoutRect(x, y, width, height));

    /// <summary>Gets the text, state, glyph and choice a draw is given.</summary>
    private static Gen<Input> Inputs => Gen.Select(
        ShortText,
        PainterInputs.States,
        Glyphs,
        Gen.Bool,
        static (text, state, glyph, flag) => new Input(text, state, glyph, flag));

    /// <summary>Gets the numbers a draw is given.</summary>
    private static Gen<Moment> Moments => Gen.Select(
        Gen.Int[0, MostCount],
        Gen.Double[-FractionReach, FractionReach],
        Gen.Double[-MostSeconds, MostSeconds],
        Gen.Bool,
        static (count, fraction, seconds, still) => new Moment(count, fraction, seconds, still));

    /// <summary>Gets everything one draw is made from.</summary>
    private static Gen<DrawParts> Parts => Gen.Select(
        Gen.OneOf(Cases),
        Inside,
        PainterInputs.SmallMetrics,
        PainterInputs.Palettes,
        Inputs,
        Moments,
        static (drawCase, bounds, metrics, palette, input, moment) => new DrawParts(drawCase, bounds, metrics, palette, input, moment));

    /// <summary>
    /// Verifies any painter draws any input at its own measured size without failing and without marking pixels far past it, and draws the same twice.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyDraw_StaysNearItsSizeAndRepeats()
    {
        var checkedCases = 0;
        Parts.Sample(
            parts =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var first = Render(parts);
                return first.Pixels.SequenceEqual(Render(parts).Pixels) && IsClearOutside(first, parts.Metrics);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Verifies a glyph passed on its own is drawn the same as the same glyph passed as a button face, by every painter that takes both.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyGlyph_DrawsTheSameAsItsFace()
    {
        var checkedCases = 0;
        Gen.Select(Gen.OneOf(Pairs), Parts).Sample(
            (pair, parts) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var byGlyph = Render(parts, pair.ByGlyph, parts.Bounds);
                return byGlyph.Pixels.SequenceEqual(Render(parts, pair.ByFace, parts.Bounds).Pixels);
            },
            iter: FuzzCounts.CostlyIterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.CostlyIterations);
    }

    /// <summary>Draws one case into a new frame, at the size its painter measures, or in the generated bounds when it has no size.</summary>
    /// <param name="parts">What the draw is given.</param>
    /// <returns>The frame's pixels and the bounds drawn in.</returns>
    private static Rendered Render(DrawParts parts)
    {
        using var frame = new CpuFrame(FrameSide, FrameSide);
        var look = PainterInputs.Look(frame.Shapes, parts.Metrics, parts.Palette, parts.Moment.HoldStill);
        var bounds = parts.Bounds;
        if (parts.Draw.Measure is { } measure)
        {
            var size = measure(look, parts.Input);
            bounds = new(bounds.X, bounds.Y, size.Width, size.Height);
        }

        return Render(parts, parts.Draw.Run, bounds);
    }

    /// <summary>Draws one call into a new frame.</summary>
    /// <param name="parts">What the draw is given.</param>
    /// <param name="draw">The call.</param>
    /// <param name="bounds">The bounds to draw in.</param>
    /// <returns>The frame's pixels and the bounds drawn in.</returns>
    private static Rendered Render(DrawParts parts, Action<DrawRequest> draw, in LayoutRect bounds)
    {
        using var frame = new CpuFrame(FrameSide, FrameSide);
        var look = PainterInputs.Look(frame.Shapes, parts.Metrics, parts.Palette, parts.Moment.HoldStill);
        using (var pass = frame.Backend.BeginFrame())
        {
            draw(new(pass, look, bounds, parts.Input, parts.Moment));
        }

        return new(frame.Backend.FramePixels.ToArray(), bounds);
    }

    /// <summary>Checks that no pixel is marked beyond the reach a control's shadow, ring or corner has past its bounds.</summary>
    /// <param name="rendered">The frame's pixels and the bounds drawn in.</param>
    /// <param name="metrics">The sizes the control was drawn with.</param>
    /// <returns><see langword="true"/> when every pixel past the reach is clear.</returns>
    private static bool IsClearOutside(Rendered rendered, in ControlMetrics metrics)
    {
        var reach = metrics.ShadowSize + metrics.FocusLine + metrics.Radius + metrics.Line;
        var area = rendered.Bounds.Inflate(reach, reach);
        for (var y = 0; y < FrameSide; y++)
        {
            for (var x = 0; x < FrameSide; x++)
            {
                var at = (y * Stride) + (x * PixelBytes);
                if (!area.Contains(x, y) && rendered.Pixels.AsSpan(at, PixelBytes).ContainsAnyExcept((byte)0))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>A frame's pixels and the bounds a control was drawn in.</summary>
    /// <param name="Pixels">The frame's pixels.</param>
    /// <param name="Bounds">The bounds.</param>
    private sealed record Rendered(byte[] Pixels, LayoutRect Bounds);

    /// <summary>What a draw is given besides its frame.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="State">The state.</param>
    /// <param name="Glyph">The glyph.</param>
    /// <param name="Flag">The on, expanded, split or closable choice.</param>
    private sealed record Input(string Text, ControlState State, GlyphKind Glyph, bool Flag);

    /// <summary>The numbers a draw is given.</summary>
    /// <param name="Count">The count of rows, segments, tone or radius.</param>
    /// <param name="Fraction">The fraction of a ring or meter.</param>
    /// <param name="Seconds">The moment of a busy indicator.</param>
    /// <param name="HoldStill">Whether moving pictures hold still.</param>
    private sealed record Moment(int Count, double Fraction, double Seconds, bool HoldStill);

    /// <summary>Everything one generated draw is made from.</summary>
    /// <param name="Draw">The painter and call.</param>
    /// <param name="Bounds">The bounds.</param>
    /// <param name="Metrics">The sizes.</param>
    /// <param name="Palette">The colours.</param>
    /// <param name="Input">The text, state and glyph.</param>
    /// <param name="Moment">The numbers.</param>
    private sealed record DrawParts(DrawCase Draw, LayoutRect Bounds, ControlMetrics Metrics, ControlPalette Palette, Input Input, Moment Moment);

    /// <summary>One painter's calls that must draw the same: a glyph on its own and as a face.</summary>
    /// <param name="Name">What is drawn, shown when a case fails.</param>
    /// <param name="ByGlyph">Draws with the glyph.</param>
    /// <param name="ByFace">Draws with the face made from the glyph.</param>
    private sealed record FacePair(string Name, Action<DrawRequest> ByGlyph, Action<DrawRequest> ByFace);

    /// <summary>One painter call to check.</summary>
    /// <param name="Name">What is drawn, shown when a case fails.</param>
    /// <param name="Measure">Measures the size to draw at, or <see langword="null"/> to draw in the generated bounds.</param>
    /// <param name="Run">Draws it.</param>
    private sealed record DrawCase(string Name, Func<ControlLook, Input, ControlSize>? Measure, Action<DrawRequest> Run)
    {
        /// <summary>Initializes a new instance of the <see cref="DrawCase"/> class that draws in the generated bounds.</summary>
        /// <param name="name">What is drawn.</param>
        /// <param name="run">Draws it.</param>
        public DrawCase(string name, Action<DrawRequest> run)
            : this(name, null, run)
        {
        }
    }

    /// <summary>The arguments of one painter call.</summary>
    /// <param name="Pass">The frame's pass.</param>
    /// <param name="Look">The look.</param>
    /// <param name="Bounds">The bounds.</param>
    /// <param name="Input">The text, state and glyph.</param>
    /// <param name="Moment">The numbers.</param>
    private sealed record DrawRequest(IFramePass Pass, ControlLook Look, LayoutRect Bounds, Input Input, Moment Moment)
    {
        /// <summary>Gets the text.</summary>
        public string Text => Input.Text;

        /// <summary>Gets the state.</summary>
        public ControlState State => Input.State;

        /// <summary>Gets the glyph.</summary>
        public GlyphKind Glyph => Input.Glyph;

        /// <summary>Gets the glyph as a button face.</summary>
        public ButtonFace Face => new(Input.Glyph, null);

        /// <summary>Gets the on, expanded, split or closable choice.</summary>
        public bool Flag => Input.Flag;

        /// <summary>Gets the count of rows, segments, tone or radius.</summary>
        public int Count => Moment.Count;

        /// <summary>Gets the fraction of a ring or meter.</summary>
        public double Fraction => Moment.Fraction;

        /// <summary>Gets the moment of a busy indicator.</summary>
        public double Seconds => Moment.Seconds;

        /// <summary>Makes list content from the text and numbers.</summary>
        /// <returns>The content.</returns>
        public ListContent List() => new([Text, "b", string.Empty], Count - 1, Count - HoverBack, Seconds) { Checked = Flag ? new HashSet<int> { 0 } : null };

        /// <summary>Makes text field content from the text and numbers.</summary>
        /// <returns>The content.</returns>
        public TextFieldContent Field() => new(Text, Text, Count - 1, Count - 1, Count, Seconds) { EndRoom = Fraction };

        /// <summary>Draws a tool button element at the bounds.</summary>
        public void DrawToolButton()
        {
            using var tool = new ToolButton { Text = Text, ShowText = Flag, Glyph = Glyph, ElementState = { Bounds = Bounds } };
            ToolButtonPainter.Draw(Pass, Look, tool, State);
        }
    }
}
