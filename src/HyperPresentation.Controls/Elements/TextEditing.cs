// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Asks a field's <see cref="TextEditHandler"/> about an edit. The edit is found by comparing the text now with the text the edit
/// would leave, so typing, pasting, dropping, suggestions and <see cref="TextField.Edit(string, int)"/> all reach the handler the
/// same way, and the comparison costs no allocation.
/// </summary>
public static class TextEditing
{
    /// <summary>Asks a handler about the change from one text to another, and works out what the field should hold.</summary>
    /// <param name="field">The field.</param>
    /// <param name="handler">The handler.</param>
    /// <param name="current">The text now.</param>
    /// <param name="proposed">The text the edit would leave, already put through the field's mask and rules.</param>
    /// <param name="caret">The caret the edit would leave.</param>
    /// <returns>The text to keep, or <see langword="null"/> text when the handler refused, and the caret to keep.</returns>
    public static TextReview Review(TextField field, TextEditHandler handler, string current, string proposed, int caret)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(proposed);
        var start = StartOfChange(current, proposed);
        var tail = EndOfChange(current, proposed, start);
        var removed = current.Length - start - tail;
        var edit = new TextEdit(current, start, removed, proposed);
        var verdict = handler(in edit);
        return verdict.Answer switch
        {
            TextEditAnswer.Refuse => new(null, caret),
            TextEditAnswer.Replace => Rewrite(field, current, start, removed, verdict.Text ?? string.Empty),
            _ => new(proposed, caret),
        };
    }

    /// <summary>Finds where two texts first differ, stepping back so a surrogate pair is never cut in two.</summary>
    /// <param name="current">The text now.</param>
    /// <param name="proposed">The text after.</param>
    /// <returns>The characters both start with.</returns>
    private static int StartOfChange(string current, string proposed)
    {
        var start = current.AsSpan().CommonPrefixLength(proposed);
        return start > 0 && char.IsHighSurrogate(current[start - 1]) ? start - 1 : start;
    }

    /// <summary>Finds how many characters two texts end with, after the first <paramref name="start"/>, leaving a surrogate pair whole.</summary>
    /// <param name="current">The text now.</param>
    /// <param name="proposed">The text after.</param>
    /// <param name="start">The characters both start with.</param>
    /// <returns>The characters both end with.</returns>
    private static int EndOfChange(string current, string proposed, int start)
    {
        var most = Math.Min(current.Length, proposed.Length) - start;
        var tail = 0;
        while (tail < most && current[current.Length - 1 - tail] == proposed[proposed.Length - 1 - tail])
        {
            tail++;
        }

        return tail > 0 && char.IsLowSurrogate(current[^tail]) ? tail - 1 : tail;
    }

    /// <summary>Puts a handler's text where the edit's text would have gone, through the field's mask and rules.</summary>
    /// <param name="field">The field.</param>
    /// <param name="current">The text now.</param>
    /// <param name="start">Where the edit replaces from.</param>
    /// <param name="removed">How many characters the edit replaces.</param>
    /// <param name="replacement">The handler's text.</param>
    /// <returns>The text to keep, and the caret after the part of the replacement that was kept.</returns>
    private static TextReview Rewrite(TextField field, string current, int start, int removed, string replacement)
    {
        var shaped = field.Shape(string.Concat(current.AsSpan(0, start), replacement, current.AsSpan(start + removed)));

        // The rules may leave out part of the replacement, so the caret goes after what of it was kept.
        // A mask fills its places in order, so there the caret goes where the replacement would end.
        var end = field.MaskSlots.Length > 0 ? start + replacement.Length : field.Shape(string.Concat(current.AsSpan(0, start), replacement)).Length;
        return new(shaped, Math.Min(end, shaped.Length));
    }
}
