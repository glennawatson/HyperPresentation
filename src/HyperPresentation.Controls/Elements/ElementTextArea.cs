// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Controls.Theming;
using HyperPresentation.Core.Input;
using HyperPresentation.Core.Layout;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Wraps, draws and moves through a multi-line text field. Lines are wrapped once per text and width and kept on the field,
/// so a frame only draws the lines in view.
/// </summary>
public static class ElementTextArea
{
    /// <summary>The share of the text size a line break is drawn as when a selection runs over it.</summary>
    private const double BreakShare = 0.5;

    /// <summary>How strong the selection shows while the field does not have the keyboard.</summary>
    private const double UnfocusedSelection = 0.35;

    /// <summary>Measures a multi-line field: its columns across and its rows down.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <returns>The size.</returns>
    public static ControlSize Measure(ControlLook look, TextField field)
    {
        var width = TextFieldPainter.Measure(look, field.Columns).Width;
        var inset = Inset(look);
        return new(width, (field.Rows * LineStep(look)) + inset + inset);
    }

    /// <summary>Gets the box the lines are drawn in, inside the frame.</summary>
    /// <param name="look">The look.</param>
    /// <param name="bounds">The field.</param>
    /// <returns>The box.</returns>
    public static LayoutRect Area(ControlLook look, in LayoutRect bounds)
    {
        var padding = look.Metrics.Padding;
        var inset = Inset(look);
        return new(bounds.X + padding, bounds.Y + inset, Math.Max(0, bounds.Width - padding - padding), Math.Max(0, bounds.Height - inset - inset));
    }

    /// <summary>Gets a field's lines, wrapping them again when its text or width has changed.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <returns>The lines.</returns>
    public static TextLines Lines(ControlLook look, TextField field)
    {
        var lines = field.Lines;
        var width = Area(look, ElementTextInput.BoxOf(look, field)).Width;
        var text = field.Composed.Text;
        if (!ReferenceEquals(lines.Source, text) || Math.Abs(lines.Width - width) > double.Epsilon || lines.Count == 0)
        {
            Wrap(look, text, width, lines);
        }

        return lines;
    }

    /// <summary>Gets the character nearest a point in a multi-line field.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The caret position.</returns>
    public static int IndexAt(ControlLook look, TextField field, double x, double y)
    {
        var lines = Lines(look, field);
        var area = Area(look, ElementTextInput.BoxOf(look, field));
        var height = LineStep(look);
        var line = Math.Clamp((int)Math.Floor((y - area.Y + field.ScrollTop) / height), 0, lines.Count - 1);
        return InLine(look, lines, line, x - area.X);
    }

    /// <summary>Gets the character nearest a distance across a line of text.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <param name="target">The distance from the text's start.</param>
    /// <returns>The position in the text.</returns>
    public static int Nearest(ControlLook look, string text, double target)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(text);
        var previous = 0.0;
        for (var i = 1; i <= text.Length; i++)
        {
            var width = look.Text.Measure(text, i, look.Body);
            if (width >= target)
            {
                return target - previous < width - target ? i - 1 : i;
            }

            previous = width;
        }

        return text.Length;
    }

    /// <summary>Lets a multi-line field use the keys that move between its lines.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="key">The key.</param>
    /// <param name="held">The modifiers held: Shift extends the selection; Home and End with Control are left to the whole text.</param>
    /// <param name="conventions">The platform's conventions: on macOS Command with Left and Right goes to the line's ends, with Up and Down to the text's.</param>
    /// <returns><see langword="true"/> when the key was used.</returns>
    public static bool Key(ControlLook look, TextField field, Key key, KeyModifiers held, in InputConventions conventions)
    {
        var whole = (held & KeyModifiers.Control) != 0;
        var lines = Lines(look, field);
        var line = LineOf(lines, field.Composed.Caret);
        var page = Math.Max(1, field.Rows - 1);
        var command = whole && conventions.CommandArrows;
        var to = key switch
        {
            Core.Input.Key.Left when command => lines.Starts[line],
            Core.Input.Key.Right when command => EndOf(lines, line),
            Core.Input.Key.Up when command => 0,
            Core.Input.Key.Down when command => field.Composed.Text.Length,
            Core.Input.Key.Up => Vertical(look, field, lines, line, -1),
            Core.Input.Key.Down => Vertical(look, field, lines, line, 1),
            Core.Input.Key.PageUp => Vertical(look, field, lines, line, -page),
            Core.Input.Key.PageDown => Vertical(look, field, lines, line, page),
            Core.Input.Key.Home when !whole => lines.Starts[line],
            Core.Input.Key.End when !whole => EndOf(lines, line),
            _ => -1,
        };

        if (to < 0)
        {
            return false;
        }

        field.MoveCaret(field.Composed.TextIndexOf(to), (held & KeyModifiers.Shift) != 0);
        return true;
    }

    /// <summary>Scrolls a field down its lines by the wheel.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="by">How far down; negative scrolls up.</param>
    /// <returns>The new scroll, which may be the old one at an end.</returns>
    public static double ScrollBy(ControlLook look, TextField field, double by)
    {
        var lines = Lines(look, field);
        var most = Math.Max(0, (lines.Count * LineStep(look)) - Area(look, ElementTextInput.BoxOf(look, field)).Height);
        return Math.Clamp(field.ScrollTop + by, 0, most);
    }

    /// <summary>Draws a multi-line field: its frame, the lines in view with the selection behind them, and the caret.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="host">The host.</param>
    /// <param name="field">The field.</param>
    /// <param name="state">Its state.</param>
    public static void Draw(IFramePass pass, ElementHost host, TextField field, ControlState state)
    {
        var look = host.Look;
        var colors = Shades.View(look, state);
        Frames.Draw(pass, look, ElementTextInput.BoxOf(look, field), colors);
        var lines = Lines(look, field);
        var area = Area(look, ElementTextInput.BoxOf(look, field));
        KeepCaretInView(look, field, lines, area);
        var clip = host.Clip;
        pass.SetClip(Clipping.Within(area, clip));
        if (field.Composed.Text.Length == 0)
        {
            look.Text.Draw(pass, field.Placeholder, area.X, area.Y + Leading(look), look.Palette.View.InactiveForeground, look.Body);
        }
        else
        {
            DrawLines(pass, look, field, lines, area, colors.Text, Shades.Has(state, ControlState.Focused));
        }

        if (Shades.Has(state, ControlState.Focused))
        {
            DrawCaret(pass, look, field, lines, area, colors.Text);
        }

        Clipping.Restore(pass, in clip);
    }

    /// <summary>Gets the text cursor of a field of several lines, where it is drawn.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="box">The field's box.</param>
    /// <returns>The cursor's rectangle in device pixels.</returns>
    public static LayoutRect CaretBounds(ControlLook look, TextField field, in LayoutRect box)
    {
        ArgumentNullException.ThrowIfNull(look);
        ArgumentNullException.ThrowIfNull(field);
        return CaretRect(look, field, Lines(look, field), Area(look, box));
    }

    /// <summary>Moves a break off the middle of a surrogate pair.</summary>
    /// <param name="text">The text.</param>
    /// <param name="at">The break, a character inside the text.</param>
    /// <returns>The break, before the pair when it would split one; the caller keeps at least one character on the line.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The break is not a character inside the text.</exception>
    public static int KeepPair(string text, [Range(0, int.MaxValue)] int at)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfNegative(at);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(at, text.Length);
        return char.IsLowSurrogate(text[at]) ? at - 1 : at;
    }

    /// <summary>Gives the scroll that puts the caret's line in view, moving no further than it has to.</summary>
    /// <param name="scrollTop">The scroll now.</param>
    /// <param name="top">The top of the caret's line.</param>
    /// <param name="height">The height of a line.</param>
    /// <param name="shown">The height of the text box.</param>
    /// <param name="most">The furthest the text can scroll.</param>
    /// <returns>The scroll, between 0 and the furthest.</returns>
    public static double CaretScroll(double scrollTop, double top, double height, double shown, double most)
    {
        // A box shorter than a line cannot show all of it, so it shows the line's top.
        var lowest = Math.Min(top + height - shown, top);
        return Math.Clamp(Math.Clamp(scrollTop, lowest, top), 0, most);
    }

    /// <summary>Gets the distance from one line to the next: the font's line with a little extra leading, which keeps long text easy to follow.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The distance.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int LineStep(ControlLook look) => look.Text.LineHeight(look.Body) + (Leading(look) << 1);

    /// <summary>Gets the extra space above and below each line's text.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Leading(ControlLook look) => look.Metrics.Spacing >> 1 >> 1;

    /// <summary>Gets the space above the first line, so it sits where a single-line field's text does.</summary>
    /// <param name="look">The look.</param>
    /// <returns>The space.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double Inset(ControlLook look) => Math.Max(0, Math.Round((look.Metrics.ControlHeight - LineStep(look)) * Painting.Ink.Half));

    /// <summary>Draws the lines in view, each with the part of the selection on it behind.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="area">The text box.</param>
    /// <param name="argb">The text colour.</param>
    /// <param name="focused">Whether the field has the keyboard, which shows the selection at full strength.</param>
    private static void DrawLines(IFramePass pass, ControlLook look, TextField field, TextLines lines, in LayoutRect area, uint argb, bool focused)
    {
        var height = LineStep(look);
        var selection = focused ? look.Palette.Selection.Background : ColorMath.WithAlpha(look.Palette.Selection.Background, UnfocusedSelection);
        for (var i = Math.Max(0, (int)(field.ScrollTop / height)); i < lines.Count; i++)
        {
            var top = area.Y + (i * height) - field.ScrollTop;
            if (top > area.Bottom)
            {
                break;
            }

            DrawSelection(pass, look, field, lines, i, new(area.X, top, area.Width, height), selection);
            look.Text.Draw(pass, lines.Texts[i], area.X, top + Leading(look), argb, look.Body);
            UnderlineComposed(pass, look, field.Composed, lines, i, new(area.X, top + Leading(look), area.Width, height), argb);
            foreach (var run in field.Underlines)
            {
                TextFieldPainter.UnderlineRun(pass, look, lines.Texts[i], run, lines.Starts[i], area.X, top + Leading(look));
            }
        }
    }

    /// <summary>Underlines the part of the composed text on one line.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="composed">What the field shows.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="line">The line.</param>
    /// <param name="row">The line's box, from the top of its text.</param>
    /// <param name="argb">The colour.</param>
    private static void UnderlineComposed(IFramePass pass, ControlLook look, ComposedText composed, TextLines lines, int line, in LayoutRect row, uint argb)
    {
        var start = lines.Starts[line];
        var text = lines.Texts[line];
        var from = Math.Max(composed.Start, start) - start;
        var to = Math.Min(composed.Start + composed.Length, start + text.Length) - start;
        if (to <= from)
        {
            return;
        }

        var left = row.X + look.Text.Measure(text, from, look.Body);
        var right = row.X + look.Text.Measure(text, to, look.Body);
        TextFieldPainter.Underline(pass, look, new(left, row.Y, right - left, look.Text.LineHeight(look.Body)), argb);
    }

    /// <summary>Draws the part of the selection on one line; a selection that runs over the line's end shows a little past it.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="line">The line.</param>
    /// <param name="row">The line's box.</param>
    /// <param name="argb">The selection colour.</param>
    private static void DrawSelection(IFramePass pass, ControlLook look, TextField field, TextLines lines, int line, in LayoutRect row, uint argb)
    {
        var start = lines.Starts[line];
        var text = lines.Texts[line];
        var composed = field.Composed;
        var selectionEnd = composed.SelectionStart + composed.SelectionLength;
        var from = Math.Max(composed.SelectionStart, start) - start;
        var to = Math.Min(selectionEnd, start + text.Length) - start;
        var runsOver = selectionEnd > start + text.Length;
        if (composed.SelectionLength == 0 || to < from || (to == from && !runsOver))
        {
            return;
        }

        var left = row.X + look.Text.Measure(text, from, look.Body);
        var right = row.X + look.Text.Measure(text, to, look.Body) + (runsOver ? look.Metrics.TextSize * BreakShare : 0);
        pass.FillRect(new(Math.Round(left), row.Y, Math.Round(right - left), row.Height), argb);
    }

    /// <summary>Gets the rectangle of the caret on its line.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="area">The text box.</param>
    /// <returns>The rectangle.</returns>
    private static LayoutRect CaretRect(ControlLook look, TextField field, TextLines lines, in LayoutRect area)
    {
        var caret = field.Composed.Caret;
        var line = LineOf(lines, caret);
        var x = area.X + look.Text.Measure(lines.Texts[line], Math.Min(caret - lines.Starts[line], lines.Texts[line].Length), look.Body);
        var top = area.Y + (line * LineStep(look)) - field.ScrollTop + Leading(look);
        return new(x, top, look.Metrics.FocusLine, look.Text.LineHeight(look.Body));
    }

    /// <summary>Draws the caret on its line.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="area">The text box.</param>
    /// <param name="argb">The colour.</param>
    private static void DrawCaret(IFramePass pass, ControlLook look, TextField field, TextLines lines, in LayoutRect area, uint argb)
    {
        var caret = CaretRect(look, field, lines, area);
        pass.FillRect(caret with { X = Math.Round(caret.X) }, argb);
    }

    /// <summary>Scrolls a field so a caret that has moved is on a line in view; a caret that has not moved leaves the wheel's scroll alone.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="area">The text box.</param>
    private static void KeepCaretInView(ControlLook look, TextField field, TextLines lines, in LayoutRect area)
    {
        var height = LineStep(look);
        var most = Math.Max(0, (lines.Count * height) - area.Height);
        var caret = field.Composed.Caret;
        if (field.KeptCaret == caret)
        {
            field.ScrollTop = Math.Clamp(field.ScrollTop, 0, most);
            return;
        }

        field.KeptCaret = caret;
        field.ScrollTop = CaretScroll(field.ScrollTop, LineOf(lines, caret) * height, height, area.Height, most);
    }

    /// <summary>Finds the position a line up or down from the caret, as near across as the caret is; past the first or last line it goes to the text's start or end.</summary>
    /// <param name="look">The look.</param>
    /// <param name="field">The field.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="line">The caret's line.</param>
    /// <param name="by">How many lines down; negative goes up.</param>
    /// <returns>The position.</returns>
    private static int Vertical(ControlLook look, TextField field, TextLines lines, int line, int by)
    {
        var target = line + by;
        if (target < 0)
        {
            return 0;
        }

        if (target >= lines.Count)
        {
            return field.Composed.Text.Length;
        }

        var x = look.Text.Measure(lines.Texts[line], Math.Min(field.Composed.Caret - lines.Starts[line], lines.Texts[line].Length), look.Body);
        return InLine(look, lines, target, x);
    }

    /// <summary>Gets the position nearest a distance across a line, kept on that line rather than the start of the next.</summary>
    /// <param name="look">The look.</param>
    /// <param name="lines">The lines.</param>
    /// <param name="line">The line.</param>
    /// <param name="x">The distance across.</param>
    /// <returns>The position in the text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int InLine(ControlLook look, TextLines lines, int line, double x) =>
        Math.Min(lines.Starts[line] + Nearest(look, lines.Texts[line], x), EndOf(lines, line));

    /// <summary>Gets the last caret position on a line: before its break, or before the space a wrapped line ends in.</summary>
    /// <param name="lines">The lines.</param>
    /// <param name="line">The line.</param>
    /// <returns>The position.</returns>
    private static int EndOf(TextLines lines, int line)
    {
        var text = lines.Texts[line];
        var end = lines.Starts[line] + text.Length;
        var wrapped = line + 1 < lines.Count && lines.Starts[line + 1] == end;
        return wrapped && text.Length > 0 && char.IsWhiteSpace(text[^1]) ? end - 1 : end;
    }

    /// <summary>Finds the line a position is on.</summary>
    /// <param name="lines">The lines.</param>
    /// <param name="index">The position.</param>
    /// <returns>The line.</returns>
    private static int LineOf(TextLines lines, int index)
    {
        var low = 0;
        var high = lines.Count - 1;
        while (low < high)
        {
            var middle = (low + high + 1) >> 1;
            if (lines.Starts[middle] <= index)
            {
                low = middle;
            }
            else
            {
                high = middle - 1;
            }
        }

        return low;
    }

    /// <summary>Wraps text to a width, paragraph by paragraph.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <param name="width">The width.</param>
    /// <param name="lines">Takes the lines.</param>
    private static void Wrap(ControlLook look, string text, double width, TextLines lines)
    {
        lines.Starts.Clear();
        lines.Texts.Clear();
        lines.Source = text;
        lines.Width = width;
        var start = 0;
        while (true)
        {
            var end = text.IndexOf('\n', start);
            end = end < 0 ? text.Length : end;
            WrapParagraph(look, text, start, end, width, lines);
            if (end >= text.Length)
            {
                return;
            }

            start = end + 1;
        }
    }

    /// <summary>Wraps one paragraph, breaking after spaces, or inside a word too long for a line.</summary>
    /// <param name="look">The look.</param>
    /// <param name="text">The text.</param>
    /// <param name="start">The paragraph's start.</param>
    /// <param name="end">The paragraph's end, before its break.</param>
    /// <param name="width">The width.</param>
    /// <param name="lines">Takes the lines.</param>
    private static void WrapParagraph(ControlLook look, string text, int start, int end, double width, TextLines lines)
    {
        var paragraph = text[start..end];
        if (paragraph.Length == 0 || width <= 0 || look.Text.Measure(paragraph, look.Body) <= width)
        {
            lines.Starts.Add(start);
            lines.Texts.Add(paragraph);
            return;
        }

        var from = 0;
        while (from < paragraph.Length)
        {
            var to = Fit(look, paragraph, from, width);
            lines.Starts.Add(start + from);
            lines.Texts.Add(paragraph[from..to]);
            from = to;
        }
    }

    /// <summary>Finds where a line that starts at a position ends: after the last space that fits, or at the last character that fits.</summary>
    /// <param name="look">The look.</param>
    /// <param name="paragraph">The paragraph.</param>
    /// <param name="from">The line's start.</param>
    /// <param name="width">The width.</param>
    /// <returns>The line's end.</returns>
    private static int Fit(ControlLook look, string paragraph, int from, double width)
    {
        var offset = look.Text.Measure(paragraph, from, look.Body);
        var lastBreak = -1;
        for (var i = from + 1; i <= paragraph.Length; i++)
        {
            if (char.IsWhiteSpace(paragraph[i - 1]))
            {
                // A space may hang past the edge; the break comes after it.
                lastBreak = i;
                continue;
            }

            if (look.Text.Measure(paragraph, i, look.Body) - offset <= width)
            {
                continue;
            }

            // A line keeps at least its first code point, whole, even when that alone is too wide.
            return lastBreak > from ? lastBreak : Math.Max(from + ElementTextInput.StepForward(paragraph, from), KeepPair(paragraph, i - 1));
        }

        return paragraph.Length;
    }
}
