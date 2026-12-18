// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Text;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Reads a <see cref="RichLabel"/>'s marks: <c>**strong**</c>, <c>`code`</c> and <c>[text](target)</c>, with a backslash showing the next
/// character as it is. A mark with no end, or with nothing inside, is shown as written.
/// </summary>
public static class RichMarkup
{
    /// <summary>The characters an escape takes: the backslash and the character it shows as it is.</summary>
    private const int EscapedLength = 2;

    /// <summary>The marker that opens and closes strong text.</summary>
    private const string StrongMark = "**";

    /// <summary>The character that shows the next one as it is.</summary>
    private const char Escape = '\\';

    /// <summary>The mark around strong text, written twice.</summary>
    private const char Star = '*';

    /// <summary>The mark around code.</summary>
    private const char Tick = '`';

    /// <summary>The start of a link's text.</summary>
    private const char Open = '[';

    /// <summary>The mark between a link's text and its target.</summary>
    private const string Between = "](";

    /// <summary>The end of a link's target.</summary>
    private const char Close = ')';

    /// <summary>Reads marked text into runs.</summary>
    /// <param name="text">The marked text.</param>
    /// <returns>The runs, in order; none for empty text.</returns>
    public static RichRun[] Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var runs = new List<RichRun>();
        var plain = new StringBuilder();
        var i = 0;
        while (i < text.Length)
        {
            var next = TryStrong(text, i, runs, plain);
            next = next < 0 ? TryCode(text, i, runs, plain) : next;
            next = next < 0 ? TryLink(text, i, runs, plain) : next;
            if (next >= 0)
            {
                i = next;
                continue;
            }

            var escaped = text[i] == Escape && i + 1 < text.Length;
            _ = plain.Append(text[escaped ? i + 1 : i]);
            i += escaped ? EscapedLength : 1;
        }

        Flush(runs, plain);
        return [.. runs];
    }

    /// <summary>Gets the text of runs without their marks, as a reader speaks it.</summary>
    /// <param name="runs">The runs.</param>
    /// <returns>The text.</returns>
    public static string PlainOf(RichRun[] runs)
    {
        var plain = new StringBuilder();
        for (var i = 0; i < runs.Length; i++)
        {
            _ = plain.Append(runs[i].Text);
        }

        return plain.ToString();
    }

    /// <summary>Reads strong text starting at a place, if it is there.</summary>
    /// <param name="text">The marked text.</param>
    /// <param name="at">The place.</param>
    /// <param name="runs">The runs read so far.</param>
    /// <param name="plain">The plain text waiting to become a run.</param>
    /// <returns>The place after it, or -1 when there is none.</returns>
    private static int TryStrong(string text, int at, List<RichRun> runs, StringBuilder plain)
    {
        if (text[at] != Star || at + 1 >= text.Length || text[at + 1] != Star)
        {
            return -1;
        }

        var start = at + StrongMark.Length;
        var end = text.IndexOf(StrongMark, start, StringComparison.Ordinal);
        return Add(text, start, end, RichRunKind.Strong, runs, plain) ? end + StrongMark.Length : -1;
    }

    /// <summary>Reads code starting at a place, if it is there.</summary>
    /// <param name="text">The marked text.</param>
    /// <param name="at">The place.</param>
    /// <param name="runs">The runs read so far.</param>
    /// <param name="plain">The plain text waiting to become a run.</param>
    /// <returns>The place after it, or -1 when there is none.</returns>
    private static int TryCode(string text, int at, List<RichRun> runs, StringBuilder plain)
    {
        if (text[at] != Tick)
        {
            return -1;
        }

        var end = text.IndexOf(Tick, at + 1);
        return Add(text, at + 1, end, RichRunKind.Code, runs, plain) ? end + 1 : -1;
    }

    /// <summary>Reads a link starting at a place, if it is there.</summary>
    /// <param name="text">The marked text.</param>
    /// <param name="at">The place.</param>
    /// <param name="runs">The runs read so far.</param>
    /// <param name="plain">The plain text waiting to become a run.</param>
    /// <returns>The place after it, or -1 when there is none.</returns>
    private static int TryLink(string text, int at, List<RichRun> runs, StringBuilder plain)
    {
        if (text[at] != Open)
        {
            return -1;
        }

        var between = text.IndexOf(Between, at + 1, StringComparison.Ordinal);
        var end = between > at + 1 ? text.IndexOf(Close, between + Between.Length) : -1;
        if (end <= between + Between.Length)
        {
            return -1;
        }

        Flush(runs, plain);
        runs.Add(new(text[(at + 1)..between], RichRunKind.Link, text[(between + Between.Length)..end]));
        return end + 1;
    }

    /// <summary>Adds a marked run when its end was found and it holds text.</summary>
    /// <param name="text">The marked text.</param>
    /// <param name="start">Where the run's text starts.</param>
    /// <param name="end">Where its end mark is, or -1.</param>
    /// <param name="kind">How it is shown.</param>
    /// <param name="runs">The runs read so far.</param>
    /// <param name="plain">The plain text waiting to become a run.</param>
    /// <returns><see langword="true"/> when it was added.</returns>
    private static bool Add(string text, int start, int end, RichRunKind kind, List<RichRun> runs, StringBuilder plain)
    {
        if (end <= start)
        {
            return false;
        }

        Flush(runs, plain);
        runs.Add(new(text[start..end], kind, string.Empty));
        return true;
    }

    /// <summary>Turns the waiting plain text into a run.</summary>
    /// <param name="runs">The runs read so far.</param>
    /// <param name="plain">The plain text waiting.</param>
    private static void Flush(List<RichRun> runs, StringBuilder plain)
    {
        if (plain.Length == 0)
        {
            return;
        }

        runs.Add(new(plain.ToString(), RichRunKind.Plain, string.Empty));
        _ = plain.Clear();
    }
}
