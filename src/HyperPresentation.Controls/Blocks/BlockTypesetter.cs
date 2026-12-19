// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Blocks;

/// <summary>Sets reading text: the style of each kind of block, the height of its lines, how wide a line may be, and where its lines break.</summary>
public static class BlockTypesetter
{
    /// <summary>The character a word ends at.</summary>
    private const char Space = ' ';

    /// <summary>The character a paragraph ends at.</summary>
    private const char NewLine = '\n';

    /// <summary>The text measured to find how wide one character is.</summary>
    private const string Digit = "0";

    /// <summary>How much bigger than body text each level of heading is, from level 1 to 6; level 0 is the body.</summary>
    private static readonly double[] HeadingScales = [1, 1.8, 1.5, 1.3, 1.15, 1.05, 1];

    /// <summary>Gets the style of a kind of block: the typography's face and size, bold and bigger for a heading.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <param name="headingLevel">0 for a paragraph, or 1 to 6.</param>
    /// <returns>The style.</returns>
    public static TextStyle StyleOf(ControlLook look, in TextTypography typography, int headingLevel)
    {
        ArgumentNullException.ThrowIfNull(look);
        var asked = TextTypography.Bounded(typography.Size, 0, 0);
        var size = asked > 0 ? asked : look.Metrics.TextSize;
        var scale = HeadingScales[Math.Clamp(headingLevel, 0, TextBlock.MostHeadingLevel)];
        return new((int)Math.Max(1, Math.Round(size * scale)), headingLevel > 0 ? TextWeight.Strong : TextWeight.Normal) { Family = typography.Family };
    }

    /// <summary>Gets the distance from one line of a style to the next.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <param name="style">The style.</param>
    /// <returns>The distance in pixels, at least the style's own line height.</returns>
    public static int LineStep(ControlLook look, in TextTypography typography, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(look);
        return Step(look.Text.LineHeight(style), typography);
    }

    /// <summary>Gets the distance from one line to the next for a line height.</summary>
    /// <param name="lineHeight">The height of a line of the text in pixels.</param>
    /// <param name="typography">How the text is set.</param>
    /// <returns>The distance in pixels, at least the line height.</returns>
    public static int Step(int lineHeight, in TextTypography typography) => (int)Math.Ceiling(lineHeight * TextTypography.Bounded(typography.LineSpacing, 1, 1));

    /// <summary>Gets the space after a block.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <param name="style">The block's style.</param>
    /// <returns>The space in pixels.</returns>
    public static int ParagraphGap(ControlLook look, in TextTypography typography, in TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(look);
        return (int)Math.Round(look.Text.LineHeight(style) * TextTypography.Bounded(typography.ParagraphSpacing, 0, 0));
    }

    /// <summary>Gets how wide a line of text may be: the room there is, or the width of the most characters the typography allows.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <param name="available">The room there is.</param>
    /// <returns>The width in pixels.</returns>
    public static double ColumnWidth(ControlLook look, in TextTypography typography, double available)
    {
        ArgumentNullException.ThrowIfNull(look);
        var room = Math.Max(0, available);
        return typography.MaxLineChars <= 0 ? room : Math.Min(room, Math.Ceiling(look.Text.Measure(Digit, StyleOf(look, typography, 0)) * typography.MaxLineChars));
    }

    /// <summary>Gets the colour of the paper: the typography's, or the window's own for a view of content.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <returns>The colour as 0xAARRGGBB.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint PaperOf(ControlLook look, in TextTypography typography) => typography.Paper != 0 ? typography.Paper : look.Palette.View.Background;

    /// <summary>Gets the colour of the text: the typography's, or the window's own for a view of content.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <returns>The colour as 0xAARRGGBB.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint InkOf(ControlLook look, in TextTypography typography) => typography.Ink != 0 ? typography.Ink : look.Palette.View.Foreground;

    /// <summary>Gets the colour a highlight is drawn in behind text: the accent, partly see through.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The colour as 0xAARRGGBB.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static uint HighlightOf(ControlLook look) => ColorMath.WithAlpha(look.Palette.Accent, Shades.RowHighlightAlpha + Shades.RowHighlightAlpha);

    /// <summary>Gets the theme's colour behind a sentence being read: lighter than a highlight.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The colour as 0xAARRGGBB.</returns>
    public static uint SentenceHighlightOf(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return ColorMath.WithAlpha(look.Palette.Accent, Shades.RowHighlightAlpha);
    }

    /// <summary>Gets the theme's colour behind a word being read: stronger than a highlight, and drawn over its sentence.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The colour as 0xAARRGGBB.</returns>
    public static uint WordHighlightOf(ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return ColorMath.WithAlpha(look.Palette.Accent, Shades.RowHighlightAlpha + Shades.RowHighlightAlpha + Shades.RowHighlightAlpha);
    }

    /// <summary>Breaks a block's text into lines no wider than a width, at spaces and at the ends of its paragraphs.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The block's text; a line break in it starts a new paragraph.</param>
    /// <param name="style">The style the text is drawn in.</param>
    /// <param name="width">The width a line may take; a word wider than it has a line of its own.</param>
    /// <returns>The lines.</returns>
    public static WrappedText Wrap(ControlLook look, string text, in TextStyle style, double width)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(text);
        var run = new WrapRun(look, text, style, width, look.Text.Measure(" ", style));
        var from = 0;
        while (true)
        {
            var end = text.IndexOf(NewLine, from);
            WrapParagraph(run, from, end < 0 ? text.Length : end);
            if (end < 0)
            {
                return new([.. run.Lines], [.. run.Starts]);
            }

            from = end + 1;
        }
    }

    /// <summary>Gets where a span of characters falls on the lines of a block.</summary>
    /// <param name="wrapped">The block's lines.</param>
    /// <param name="line">The line.</param>
    /// <param name="start">The span's first character in the block's text.</param>
    /// <param name="length">The span's length.</param>
    /// <param name="from">Receives the span's first character on the line, counted from the line's own start.</param>
    /// <param name="to">Receives the character after the span's last on the line.</param>
    /// <returns><see langword="true"/> when the span covers any of the line.</returns>
    public static bool SpanOnLine(WrappedText wrapped, int line, int start, int length, out int from, out int to)
    {
        ArgumentNullException.ThrowIfNull(wrapped);
        from = 0;
        to = 0;
        if (length <= 0 || (uint)line >= (uint)Math.Min(wrapped.Lines.Length, wrapped.Starts.Length))
        {
            return false;
        }

        // Longs, because a span can start or end near the limit of an int.
        long lineStart = wrapped.Starts[line];
        var first = Math.Clamp(Math.Max(start, lineStart) - lineStart, 0, wrapped.Lines[line].Length);
        var last = Math.Clamp(Math.Min((long)start + length, lineStart + wrapped.Lines[line].Length) - lineStart, 0, wrapped.Lines[line].Length);
        from = (int)first;
        to = (int)last;
        return to > from;
    }

    /// <summary>Breaks one paragraph into lines.</summary>
    /// <param name="run">The text being wrapped, and the lines found.</param>
    /// <param name="from">The paragraph's first character.</param>
    /// <param name="to">The character after its last.</param>
    private static void WrapParagraph(WrapRun run, int from, int to)
    {
        var lineStart = -1;
        var lineEnd = -1;
        var used = 0.0;
        var at = from;
        while (NextWord(run.Text, ref at, to, out var wordStart, out var wordEnd))
        {
            var word = run.Look.Text.Measure(run.Text.AsSpan(wordStart, wordEnd - wordStart), run.Style);
            if (lineStart >= 0 && used + run.Gap + word > run.Width)
            {
                run.Emit(lineStart, lineEnd);
                lineStart = -1;
            }

            used = lineStart < 0 ? word : used + run.Gap + word;
            lineStart = lineStart < 0 ? wordStart : lineStart;
            lineEnd = wordEnd;
        }

        // A paragraph with no words is one empty line, so a blank line in the text still takes its place.
        run.Emit(lineStart < 0 ? from : lineStart, lineStart < 0 ? from : lineEnd);
    }

    /// <summary>Finds the next word of a paragraph.</summary>
    /// <param name="text">The block's text.</param>
    /// <param name="at">Where to look from; moved past the word.</param>
    /// <param name="to">The character after the paragraph's last.</param>
    /// <param name="start">Receives the word's first character.</param>
    /// <param name="end">Receives the character after its last.</param>
    /// <returns><see langword="true"/> when there is a word.</returns>
    private static bool NextWord(string text, ref int at, int to, out int start, out int end)
    {
        start = at;
        while (start < to && text[start] == Space)
        {
            start++;
        }

        end = start;
        while (end < to && text[end] != Space)
        {
            end++;
        }

        at = end;
        return end > start;
    }
}
