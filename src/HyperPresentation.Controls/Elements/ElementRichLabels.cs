// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Blocks;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Shapes;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>Wraps, measures, draws, drives and names a <see cref="RichLabel"/>.</summary>
public static class ElementRichLabels
{
    /// <summary>The character a word ends at.</summary>
    private const char Space = ' ';

    /// <summary>The character a line ends at.</summary>
    private const char NewLine = '\n';

    /// <summary>Gets whether an element is a rich label, which stretches across a column so it wraps to it.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool Owns(IElement element) => element is RichLabel;

    /// <summary>Gets whether an element is a rich label with a link, which takes the keyboard.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool TakesKeyboard(IElement element) => element is RichLabel { LinkCount: > 0 };

    /// <summary>Measures a rich label wrapped to a width: its widest line across and its lines down.</summary>
    /// <param name="look">The look.</param>
    /// <param name="label">The label.</param>
    /// <param name="width">The width it may take; infinite for no wrapping but at line ends.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, RichLabel label, double width)
    {
        var lines = Wrap(look, label, width);
        return new(Math.Ceiling(lines.Widest), Math.Max(lines.Count * LineStep(look, label.Typography), look.Metrics.RowHeight));
    }

    /// <summary>Places a label's words on lines for a width, keeping the last placing when the text and width are the same.</summary>
    /// <param name="look">The look.</param>
    /// <param name="label">The label.</param>
    /// <param name="width">The width.</param>
    /// <returns>The placed words.</returns>
    public static RichLines Wrap(ControlLook look, RichLabel label, double width)
    {
        var lines = label.Lines;
        var typography = label.Typography;
        if (ReferenceEquals(lines.Source, label.Text) && SameWidth(lines.Width, width) && lines.Typography == typography && lines.TextSize == look.Metrics.TextSize)
        {
            return lines;
        }

        lines.Pieces.Clear();
        lines.Source = label.Text;
        lines.Width = width;
        lines.Typography = typography;
        lines.TextSize = look.Metrics.TextSize;
        var room = BlockTypesetter.ColumnWidth(look, typography, width);
        var place = new RichPlace(0, 0, 0);
        var start = 0;
        for (var run = 0; run < label.Runs.Length; run++)
        {
            place = WrapRun(look, new(label.Runs, typography, run, room, start), lines, place);
            start += label.Runs[run].Text.Length;
        }

        lines.Count = place.Line + 1;
        lines.Widest = Math.Max(place.Widest, place.X);
        return lines;
    }

    /// <summary>Draws a rich label: each word in its run's face and colour, links underlined, the link the keyboard is on outlined.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="state">Its state.</param>
    /// <returns><see langword="true"/> when it was a rich label.</returns>
    public static bool Draw(IFramePass pass, ControlLook look, IElement element, ControlState state)
    {
        if (element is not RichLabel label)
        {
            return false;
        }

        var pieces = Wrap(look, label, label.Bounds.Width).Pieces;
        var typography = label.Typography;
        var focused = Shades.Has(state, ControlState.Focused);
        var disabled = Shades.Has(state, ControlState.Disabled);
        if (typography.Paper != 0)
        {
            pass.FillRect(label.Bounds, typography.Paper);
        }

        for (var i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            var run = label.Runs[piece.Run];
            var style = StyleOf(look, typography, run.Kind);
            var row = RowOf(look, label, piece.Line);
            var top = Labels.TopOf(look, row, style);
            var ink = InkOf(look.Palette.Window, typography, run.Kind, disabled);
            DrawHighlights(pass, look, label, piece, new(style, (int)row.Height, row.Y));
            look.Text.Draw(pass, piece.Text, row.X + piece.X, top, ink, style);
            if (run.Kind == RichRunKind.Link && StartsSpan(pieces, i))
            {
                DrawLinkMarks(pass, look, new(row.X + piece.X, top, SpanWidth(pieces, i), look.Text.LineHeight(style)), ink, LinkState(label, piece.Run, focused));
            }
        }

        return true;
    }

    /// <summary>Gets the run of the link at a point on a label, or -1.</summary>
    /// <param name="look">The look.</param>
    /// <param name="label">The label.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The link's run, or -1.</returns>
    public static int LinkAt(ControlLook look, RichLabel label, double x, double y)
    {
        var pieces = Wrap(look, label, label.Bounds.Width).Pieces;
        for (var i = 0; i < pieces.Count; i++)
        {
            var piece = pieces[i];
            var row = RowOf(look, label, piece.Line);
            var left = row.X + piece.X;
            if (label.Runs[piece.Run].Kind == RichRunKind.Link && y >= row.Y && y < row.Bottom && x >= left && x < left + ReachOf(pieces, i))
            {
                return piece.Run;
            }
        }

        return -1;
    }

    /// <summary>Lights the link under the pointer.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The pointer's x.</param>
    /// <param name="y">The pointer's y.</param>
    /// <returns><see langword="true"/> when the lit link changed.</returns>
    public static bool Hover(ControlLook look, IElement element, double x, double y)
    {
        if (element is not RichLabel label)
        {
            return false;
        }

        var link = LinkAt(look, label, x, y);
        if (link == label.HoverLink)
        {
            return false;
        }

        label.HoverLink = link;
        label.Invalidate(false);
        return true;
    }

    /// <summary>Puts out the lit link once the pointer leaves.</summary>
    /// <param name="element">The element.</param>
    public static void Leave(IElement element)
    {
        if (element is RichLabel label)
        {
            label.HoverLink = -1;
        }
    }

    /// <summary>Opens the link clicked, and puts the keyboard on it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="element">The element.</param>
    /// <param name="x">The click's x.</param>
    /// <param name="y">The click's y.</param>
    /// <returns><see langword="true"/> when it was a rich label.</returns>
    public static bool Click(ControlLook look, IElement element, double x, double y)
    {
        if (element is not RichLabel label)
        {
            return false;
        }

        var link = LinkAt(look, label, x, y);
        if (link >= 0)
        {
            label.FocusLink = link;
            label.Open(link);
        }

        return true;
    }

    /// <summary>Opens the link the keyboard is on with Enter or Space.</summary>
    /// <param name="element">The element.</param>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(IElement element, Key key)
    {
        if (element is not RichLabel { FocusLink: >= 0 } label || key is not (Core.Input.Key.Enter or Core.Input.Key.Space))
        {
            return false;
        }

        label.Open(label.FocusLink);
        return true;
    }

    /// <summary>Moves the keyboard to a focused rich label's next or previous link with Tab or Shift+Tab, before it leaves the label.</summary>
    /// <param name="host">The host.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held.</param>
    /// <returns><see langword="true"/> when the keyboard moved to another link.</returns>
    public static bool Tab(ElementHost host, Key key, KeyModifiers held)
    {
        if (key != Core.Input.Key.Tab || (held & KeyModifiers.Control) != 0 || host.Focused is not RichLabel label || !ElementInput.IsUsable(label))
        {
            return false;
        }

        var next = NextLink(label, label.FocusLink, (held & KeyModifiers.Shift) != 0);
        if (next < 0)
        {
            return false;
        }

        label.FocusLink = next;
        label.Invalidate(false);
        host.FocusVisible = true;
        return true;
    }

    /// <summary>Puts the keyboard on the link at the end focus came in from: the first going forwards, the last going back.</summary>
    /// <param name="focused">The control the keyboard moved to.</param>
    /// <param name="backwards">Whether the keyboard moved backwards.</param>
    public static void Entered(IElement? focused, bool backwards)
    {
        if (focused is RichLabel label)
        {
            label.FocusLink = NextLink(label, backwards ? label.Runs.Length : -1, backwards);
        }
    }

    /// <summary>Gets the role of a rich label: a link when it holds one, otherwise a label.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The role, or <see langword="null"/> for another kind.</returns>
    public static AccessibleRole? RoleOf(IElement element) => element switch
    {
        RichLabel { LinkCount: > 0 } => AccessibleRole.Link,
        RichLabel => AccessibleRole.Label,
        _ => null,
    };

    /// <summary>Gets the name a reader speaks: the link the keyboard is on, otherwise the text without its marks.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name, or <see langword="null"/> for another kind.</returns>
    public static string? NameOf(IElement element) => element switch
    {
        RichLabel { FocusLink: >= 0 } label => label.Runs[label.FocusLink].Text,
        RichLabel label => label.PlainText,
        _ => null,
    };

    /// <summary>Gets the value a reader follows: the target of the link the keyboard is on.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The value, or <see langword="null"/> for another kind or no link.</returns>
    public static object? ValueOf(IElement element) => element is RichLabel { FocusLink: >= 0 } label ? label.Runs[label.FocusLink].Target : null;

    /// <summary>Places one run's words after the words before it, starting a line at each line end and where a word will not fit.</summary>
    /// <param name="look">The look.</param>
    /// <param name="at">The run, how the text is set, the width to wrap to and where the run starts in the text without marks.</param>
    /// <param name="lines">The placed words.</param>
    /// <param name="place">Where the run starts.</param>
    /// <returns>Where the next run starts.</returns>
    private static RichPlace WrapRun(ControlLook look, in RichRunAt at, RichLines lines, RichPlace place)
    {
        var run = at.Run;
        var width = at.Width;
        var text = at.Runs[run].Text;
        var style = StyleOf(look, at.Typography, at.Runs[run].Kind);
        var i = 0;
        while (i < text.Length)
        {
            if (text[i] == NewLine)
            {
                place = new(0, place.Line + 1, Math.Max(place.Widest, place.X));
                i++;
                continue;
            }

            var wordEnd = EndOf(text, i, false);
            var end = EndOf(text, wordEnd, true);
            var word = look.Text.Measure(text[i..wordEnd], style);
            if (place.X > 0 && place.X + word > width)
            {
                place = new(0, place.Line + 1, Math.Max(place.Widest, place.X));
            }

            var piece = text[i..end];
            lines.Pieces.Add(new(piece, run, place.X, place.Line, word, at.Start + i));
            place = new(place.X + look.Text.Measure(piece, style), place.Line, Math.Max(place.Widest, place.X + word));
            i = end;
        }

        return place;
    }

    /// <summary>Gets whether a word starts a run's span on its line: the first word, or the first after another run or line.</summary>
    /// <param name="pieces">The placed words.</param>
    /// <param name="index">The word.</param>
    /// <returns><see langword="true"/> when it starts a span.</returns>
    private static bool StartsSpan(List<RichPiece> pieces, int index) => index == 0 || !SameSpan(pieces[index - 1], pieces[index]);

    /// <summary>Gets the width of a run's span on a line, from a word that starts it to the end of the last word in it.</summary>
    /// <param name="pieces">The placed words.</param>
    /// <param name="index">The word that starts the span.</param>
    /// <returns>The width.</returns>
    private static double SpanWidth(List<RichPiece> pieces, int index)
    {
        var last = index;
        while (last + 1 < pieces.Count && SameSpan(pieces[last], pieces[last + 1]))
        {
            last++;
        }

        return pieces[last].X + pieces[last].InkWidth - pieces[index].X;
    }

    /// <summary>Gets how far a word reaches: through its spaces when the next word on its line is from the same run, so the gap is part of a link.</summary>
    /// <param name="pieces">The placed words.</param>
    /// <param name="index">The word.</param>
    /// <returns>The width.</returns>
    private static double ReachOf(List<RichPiece> pieces, int index)
    {
        var piece = pieces[index];
        return index + 1 < pieces.Count && SameSpan(piece, pieces[index + 1]) ? pieces[index + 1].X - piece.X : piece.InkWidth;
    }

    /// <summary>Gets whether two words are from the same run on the same line.</summary>
    /// <param name="first">The first word.</param>
    /// <param name="second">The second word.</param>
    /// <returns><see langword="true"/> when they are.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SameSpan(in RichPiece first, in RichPiece second) => first.Run == second.Run && first.Line == second.Line;

    /// <summary>Gets whether two widths are the same, counting two infinite widths as the same.</summary>
    /// <param name="placed">The width the words were placed in.</param>
    /// <param name="width">The width asked for.</param>
    /// <returns><see langword="true"/> when they are the same.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SameWidth(double placed, double width) => double.IsInfinity(width) ? double.IsInfinity(placed) : Math.Abs(placed - width) <= double.Epsilon;

    /// <summary>Gets where a word, or the spaces after it, ends.</summary>
    /// <param name="text">The text.</param>
    /// <param name="start">Where to start.</param>
    /// <param name="spaces">Whether to pass spaces rather than a word.</param>
    /// <returns>The end.</returns>
    private static int EndOf(string text, int start, bool spaces)
    {
        var end = start;
        while (end < text.Length && text[end] != NewLine && (text[end] == Space) == spaces)
        {
            end++;
        }

        return end;
    }

    /// <summary>Gets the next or previous link run after a run.</summary>
    /// <param name="label">The label.</param>
    /// <param name="from">The run to start after.</param>
    /// <param name="backwards">Whether to look back.</param>
    /// <returns>The link's run, or -1.</returns>
    private static int NextLink(RichLabel label, int from, bool backwards)
    {
        var step = backwards ? -1 : 1;
        for (var run = from + step; run >= 0 && run < label.Runs.Length; run += step)
        {
            if (label.Runs[run].Kind == RichRunKind.Link)
            {
                return run;
            }
        }

        return -1;
    }

    /// <summary>Gets the row a line is drawn in; a label taller than its lines has them centred down it.</summary>
    /// <param name="look">The look.</param>
    /// <param name="label">The label.</param>
    /// <param name="line">The line.</param>
    /// <returns>The row.</returns>
    private static LayoutRect RowOf(ControlLook look, RichLabel label, int line)
    {
        var bounds = label.Bounds;
        var step = LineStep(look, label.Typography);
        var spare = Math.Max(0, bounds.Height - (label.Lines.Count * step));
        return new(bounds.X, Math.Round(bounds.Y + (spare * Painting.Ink.Half)) + (line * step), bounds.Width, step);
    }

    /// <summary>Gets the underline and outline state of a link: lit under the pointer, outlined when the keyboard is on it.</summary>
    /// <param name="label">The label.</param>
    /// <param name="run">The link's run.</param>
    /// <param name="focused">Whether the label has the keyboard.</param>
    /// <returns>The state.</returns>
    private static ControlState LinkState(RichLabel label, int run, bool focused) =>
        (run == label.HoverLink ? ControlState.Hovered : ControlState.None) | (focused && run == label.FocusLink ? ControlState.Focused : ControlState.None);

    /// <summary>Draws a link word's underline, thicker under the pointer, and its outline when the keyboard is on it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="word">The word's box: its line's text top and height.</param>
    /// <param name="ink">The link's colour.</param>
    /// <param name="state">Whether it is lit or has the keyboard.</param>
    private static void DrawLinkMarks(IFramePass pass, ControlLook look, in LayoutRect word, uint ink, ControlState state)
    {
        var line = look.Metrics.Line;
        var thickness = Shades.Has(state, ControlState.Hovered) ? look.Metrics.FocusLine : line;
        pass.FillRect(new(word.X, word.Bottom - line - thickness, Math.Ceiling(word.Width), thickness), ink);
        if (!Shades.Has(state, ControlState.Focused))
        {
            return;
        }

        var box = new LayoutRect(word.X - line, word.Y, Math.Ceiling(word.Width) + line + line, word.Height);
        ShapePainter.Outline(pass, look.Shapes, box, look.Metrics.SmallRadius, look.Palette.Accent, look.Metrics.FocusLine);
    }

    /// <summary>Draws the highlights that fall on a word and the spaces after it, behind the word.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="label">The label.</param>
    /// <param name="piece">The word.</param>
    /// <param name="place">The word's style, the height of its line and where the line starts.</param>
    private static void DrawHighlights(IFramePass pass, ControlLook look, RichLabel label, in RichPiece piece, in BlockPlace place)
    {
        var all = label.SortedHighlights;
        var colour = BlockTypesetter.HighlightOf(look);
        for (var at = BlockHighlights.FirstOf(all, 0); at < all.Length && all[at].Block == 0; at++)
        {
            var from = Math.Max(0, all[at].Start - piece.Start);
            var to = (int)Math.Min(piece.Text.Length, (long)all[at].Start + all[at].Length - piece.Start);
            if (to <= from)
            {
                continue;
            }

            var left = label.Bounds.X + piece.X + look.Text.Measure(piece.Text, from, place.Style);
            var right = label.Bounds.X + piece.X + look.Text.Measure(piece.Text, to, place.Style);
            pass.FillRect(new(left, place.Top, right - left, place.Step), colour);
        }
    }

    /// <summary>Gets the face of a run.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <param name="kind">The run's kind.</param>
    /// <returns>The style.</returns>
    private static TextStyle StyleOf(ControlLook look, in TextTypography typography, RichRunKind kind)
    {
        var body = BlockTypesetter.StyleOf(look, typography, 0);
        return kind switch
        {
            RichRunKind.Strong => body with { Weight = TextWeight.Strong },
            RichRunKind.Code => body with { Family = TextFamily.Mono },
            _ => body,
        };
    }

    /// <summary>Gets the colour of a run.</summary>
    /// <param name="window">The window colours.</param>
    /// <param name="typography">How the text is set.</param>
    /// <param name="kind">The run's kind.</param>
    /// <param name="disabled">Whether the label is disabled.</param>
    /// <returns>The colour.</returns>
    private static uint InkOf(in Theming.ColorSet window, in TextTypography typography, RichRunKind kind, bool disabled) => kind switch
    {
        _ when disabled => window.InactiveForeground,
        RichRunKind.Link => window.LinkForeground,
        _ => typography.Ink != 0 ? typography.Ink : window.Foreground,
    };

    /// <summary>Gets the distance from one line to the next: the tallest of the faces a run can use, spaced as the typography asks.</summary>
    /// <param name="look">The look.</param>
    /// <param name="typography">How the text is set.</param>
    /// <returns>The distance.</returns>
    private static int LineStep(ControlLook look, in TextTypography typography)
    {
        var tallest = Math.Max(
            look.Text.LineHeight(StyleOf(look, typography, RichRunKind.Plain)),
            Math.Max(look.Text.LineHeight(StyleOf(look, typography, RichRunKind.Strong)), look.Text.LineHeight(StyleOf(look, typography, RichRunKind.Code))));
        return BlockTypesetter.Step(tallest, typography);
    }
}
