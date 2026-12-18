// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Blocks;

/// <summary>Draws a block list: the paper, the current block, the highlights and the lines of each block on the screen.</summary>
public static class BlockListPainter
{
    /// <summary>The current block's wash, as a share of the accent.</summary>
    private const double CurrentWash = 0.1;

    /// <summary>Draws the list and brings it up to date first.</summary>
    /// <param name="content">The list.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="frame">Where and when the list is drawn.</param>
    /// <returns><see langword="false"/>, as a list only changes when it is asked to.</returns>
    public static bool Paint(BlockListContent content, IFramePass pass, in CanvasFrame frame)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(pass);
        var look = frame.Look;
        BlockListScroll.Sync(content, look, frame.Bounds);
        ShapePainter.Box(pass, look.Shapes, frame.Bounds, 0, BlockTypesetter.PaperOf(look, content.Typography), 0, 0);
        if (content.FirstShown >= 0)
        {
            for (var i = content.FirstShown; i <= content.LastShown; i++)
            {
                DrawBlock(content, pass, look, frame.Bounds, i);
            }
        }

        content.Tree.Publish(frame.Bounds);
        return false;
    }

    /// <summary>Draws one block, if it is in hand.</summary>
    /// <param name="content">The list.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    /// <param name="index">The block's number.</param>
    private static void DrawBlock(BlockListContent content, IFramePass pass, ControlLook look, in LayoutRect view, int index)
    {
        if (content.Store.Get(index) is not { } block || content.Flow.LinesOf(index) is not { } lines)
        {
            return;
        }

        var typography = content.Typography;
        var style = BlockTypesetter.StyleOf(look, typography, block.HeadingLevel);
        var step = BlockTypesetter.LineStep(look, typography, style);
        var top = view.Y + content.Flow.TopOf(index) - content.Pane.Scroll.Y;
        if (index == content.Current)
        {
            DrawCurrent(content, pass, look, view, top, content.Flow.HeightOf(index) - BlockTypesetter.ParagraphGap(look, typography, style));
        }

        DrawHighlights(content, pass, look, index, lines, new(style, step, top));
        var ink = InkOf(content, look, index);
        var lift = (step - look.Text.LineHeight(style)) / Divisors.Half;
        for (var line = 0; line < lines.Lines.Length; line++)
        {
            look.Text.Draw(pass, lines.Lines[line], content.ColumnX, top + (line * step) + lift, ink, style);
        }
    }

    /// <summary>Gets the colour a block's text is drawn in: the ink, faded when it is not the current block.</summary>
    /// <param name="content">The list.</param>
    /// <param name="look">The look.</param>
    /// <param name="index">The block's number.</param>
    /// <returns>The colour as 0xAARRGGBB.</returns>
    private static uint InkOf(BlockListContent content, ControlLook look, int index)
    {
        var ink = BlockTypesetter.InkOf(look, content.Typography);
        return content.Current >= 0 && index != content.Current
            ? ColorMath.Mix(ink, BlockTypesetter.PaperOf(look, content.Typography), Math.Clamp(content.Dimming, 0, 1))
            : ink;
    }

    /// <summary>Draws the wash and the bar behind the current block.</summary>
    /// <param name="content">The list.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    /// <param name="top">Where the block starts.</param>
    /// <param name="height">The block's height without the space after it.</param>
    private static void DrawCurrent(BlockListContent content, IFramePass pass, ControlLook look, in LayoutRect view, double top, double height)
    {
        var edge = look.Metrics.Padding;
        var box = new LayoutRect(content.ColumnX - edge, top, content.ColumnWidth + edge + edge, height);
        ShapePainter.Box(pass, look.Shapes, box, look.Metrics.Radius, ColorMath.WithAlpha(look.Palette.Accent, CurrentWash), 0, 0);
        ShapePainter.Box(pass, look.Shapes, new(box.X, box.Y, look.Metrics.FocusLine + look.Metrics.FocusLine, box.Height), 0, look.Palette.Accent, 0, 0);
    }

    /// <summary>Draws a block's colours behind its text: the sentence being read, the highlights over it, and the word over both.</summary>
    /// <param name="content">The list.</param>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="index">The block's number.</param>
    /// <param name="lines">The block's lines.</param>
    /// <param name="setting">How the block's lines are set and where it starts.</param>
    private static void DrawHighlights(BlockListContent content, IFramePass pass, ControlLook look, int index, WrappedText lines, in BlockPlace setting)
    {
        var surface = new BlockSurface(pass, look, lines, content.ColumnX);
        if (content.SentenceHighlight is { } sentence && Marks(sentence, index))
        {
            DrawSpan(surface, setting, sentence, Chosen(content.SentenceHighlightColor, BlockTypesetter.SentenceHighlightOf(look)));
        }

        var all = content.Highlights;
        var colour = Chosen(content.HighlightColor, BlockTypesetter.HighlightOf(look));
        for (var at = BlockHighlights.FirstOf(all, index); at < all.Length && all[at].Block == index; at++)
        {
            DrawSpan(surface, setting, all[at], colour);
        }

        if (content.WordHighlight is { } word && Marks(word, index))
        {
            DrawSpan(surface, setting, word, Chosen(content.WordHighlightColor, BlockTypesetter.WordHighlightOf(look)));
        }
    }

    /// <summary>Gets whether a span marks characters of a block.</summary>
    /// <param name="span">The span.</param>
    /// <param name="index">The block's number.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool Marks(in TextHighlight span, int index) => span.Block == index && span.Start >= 0 && span.Length > 0;

    /// <summary>Gets the colour set, or the theme's when none is.</summary>
    /// <param name="set">The colour set, or 0.</param>
    /// <param name="theme">The theme's colour.</param>
    /// <returns>The colour.</returns>
    private static uint Chosen(uint set, uint theme) => set != 0 ? set : theme;

    /// <summary>Draws one span's colour behind the part of each line it covers.</summary>
    /// <param name="surface">What is drawn on.</param>
    /// <param name="setting">How the block's lines are set and where it starts.</param>
    /// <param name="span">The span.</param>
    /// <param name="colour">The colour.</param>
    private static void DrawSpan(in BlockSurface surface, in BlockPlace setting, in TextHighlight span, uint colour)
    {
        var lines = surface.Lines;
        var look = surface.Look;
        for (var line = 0; line < lines.Lines.Length; line++)
        {
            if (!BlockTypesetter.SpanOnLine(lines, line, span.Start, span.Length, out var from, out var to))
            {
                continue;
            }

            var left = surface.X + look.Text.Measure(lines.Lines[line], from, setting.Style);
            var right = surface.X + look.Text.Measure(lines.Lines[line], to, setting.Style);
            ShapePainter.Box(surface.Pass, look.Shapes, new(left, setting.Top + (line * setting.Step), right - left, setting.Step), 0, colour, 0, 0);
        }
    }

    /// <summary>What one block's colours are drawn on.</summary>
    /// <param name="Pass">The frame.</param>
    /// <param name="Look">The look.</param>
    /// <param name="Lines">The block's lines.</param>
    /// <param name="X">The left edge of the column of text.</param>
    private readonly record struct BlockSurface(IFramePass Pass, ControlLook Look, WrappedText Lines, double X);
}
