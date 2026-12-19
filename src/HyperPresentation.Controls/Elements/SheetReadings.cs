// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Sheets;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Describes the sheet shown by a <see cref="SheetView"/> to screen readers, from what its reader says is on it.</summary>
internal static class SheetReadings
{
    /// <summary>Gets whether the app has nothing newer to say of the sheet shown than what is kept.</summary>
    /// <param name="view">The view.</param>
    /// <returns><see langword="true"/> when there is nothing to read.</returns>
    internal static bool IsCurrent(SheetView view) =>
        view.Reader is not { } reader
        || (uint)view.CurrentSheet >= (uint)view.Layout.Count
        || (view.LastReading is { } last && last.Key == new SheetReadingKey(reader, view.CurrentSheet, view.ReadingVersion));

    /// <summary>Reads the sheet shown and keeps what it says, unless that is kept already. Call it on the window thread.</summary>
    /// <param name="view">The view.</param>
    internal static void Read(SheetView view)
    {
        if (IsCurrent(view))
        {
            return;
        }

        // Kept as one value, as screen readers ask from threads of their own.
        var key = new SheetReadingKey(view.Reader!, view.CurrentSheet, view.ReadingVersion);
        view.LastReading = new(key, key.Reader.Read(key.Sheet));
    }

    /// <summary>Gets what was last read of the sheet shown.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The sheet's text and parts, or <see langword="null"/> when they are not known.</returns>
    internal static SheetReading? Kept(SheetView view) =>
        view.LastReading is { } last && last.Key.Reader == view.Reader && last.Key.Sheet == view.CurrentSheet ? last.Reading : null;

    /// <summary>Gets what a screen reader calls the view: the sheet shown, when the app names it, else the view's label.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The name.</returns>
    internal static string NameOf(SheetView view) => Kept(view) is { Name.Length: > 0 } reading ? reading.Name : view.Label;

    /// <summary>Gets a longer note on the sheet shown.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The note, or <see langword="null"/> when there is none.</returns>
    internal static string? DescriptionOf(IElement element) => element is SheetView view && Kept(view) is { Description.Length: > 0 } reading ? reading.Description : null;

    /// <summary>Gets the sheet's text for a screen reader.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The text with its caret and selection, empty while it is not known, or <see langword="null"/> when the app gives none.</returns>
    internal static AccessibleText? TextOf(SheetView view)
    {
        if (view.Reader is null)
        {
            return null;
        }

        return Kept(view) is { } reading ? new(reading.Text, reading.Caret, reading.SelectionStart, reading.SelectionEnd) : AccessibleText.Plain(string.Empty);
    }

    /// <summary>Describes a part of the sheet.</summary>
    /// <param name="view">The view.</param>
    /// <param name="index">The part.</param>
    /// <returns>The part, which has no name when the sheet has changed since it was asked for.</returns>
    internal static AccessiblePart Describe(SheetView view, int index)
    {
        if (Kept(view) is not { } reading || (uint)index >= (uint)reading.Parts.Count)
        {
            return new(string.Empty, string.Empty, false, true, default);
        }

        var part = reading.Parts[index];
        return new(part.Name, part.Description, false, false, ElementSheets.PlaceOf(view, view.CurrentSheet).ToWindow(part.Area))
        {
            Role = part.Role,
            States = part.States,
            HeadingLevel = part.HeadingLevel,
            Position = part.Position,
            SetSize = part.SetSize,
            Text = part.Text is { } text ? AccessibleText.Plain(text) : null,
            IsStatic = !part.IsUsable,
        };
    }

    /// <summary>Finds the part under a window point, the last one where they overlap.</summary>
    /// <param name="view">The view.</param>
    /// <param name="x">The point's x.</param>
    /// <param name="y">The point's y.</param>
    /// <returns>The part, or -1.</returns>
    internal static int At(SheetView view, double x, double y)
    {
        var point = ElementSheets.PointAt(view, x, y);
        if (point.Sheet != view.CurrentSheet || Kept(view) is not { } reading)
        {
            return -1;
        }

        for (var at = reading.Parts.Count - 1; at >= 0; at--)
        {
            if (reading.Parts[at].Area.Contains(point.X, point.Y))
            {
                return at;
            }
        }

        return -1;
    }

    /// <summary>Gets the box of the caret drawn on the sheets, which a magnifier follows.</summary>
    /// <param name="view">The view.</param>
    /// <returns>The box in the window, or <see langword="null"/> when no caret is shown.</returns>
    internal static LayoutRect? CaretOf(SheetView view)
    {
        var marks = view.Marks;
        for (var at = 0; at < marks.Count; at++)
        {
            var mark = marks[at];
            if (mark.Kind == SheetMarkKind.Caret && (uint)mark.Sheet < (uint)view.Layout.Count)
            {
                return ElementSheets.PlaceOf(view, mark.Sheet).ToWindow(new(mark.X, mark.Y, mark.Width, mark.Height));
            }
        }

        return null;
    }
}
