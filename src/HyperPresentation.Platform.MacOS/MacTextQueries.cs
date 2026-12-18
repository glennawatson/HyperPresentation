// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS.Cocoa;

namespace HyperPresentation.Platform.MacOS;

/// <summary>
/// Answers the questions VoiceOver asks of an element that reads its text by range, line and index. The answers follow
/// <c>NSAccessibilityNavigableStaticText</c>: a line ends at a line feed and, as Apple prefers, the range of a line includes it. The
/// methods touch no AppKit object, so they are tested without a Mac.
/// </summary>
/// <remarks>
/// Sources: NSAccessibilityNavigableStaticText accessibilityString(for:), accessibilityRange(forLine:), accessibilityLine(for:) and
/// accessibilityFrame(for:), and NSAccessibilityStaticText accessibilityVisibleCharacterRange. Part of the native layer: it is internal
/// because only the element class of the bridge asks.
/// </remarks>
[SupportedOSPlatform("macos26.0")]
internal static class MacTextQueries
{
    /// <summary>The line feed that ends a line.</summary>
    private const char LineFeed = '\n';

    /// <summary>Finds the number of the line that holds a character, counting from 0. An index past the end is on the last line.</summary>
    /// <param name="text">The text.</param>
    /// <param name="index">The index of a character.</param>
    /// <returns>The line.</returns>
    internal static long LineForIndex(string text, long index)
    {
        ArgumentNullException.ThrowIfNull(text);
        var end = (int)Math.Clamp(index, 0, text.Length);
        return text.AsSpan(0, end).Count(LineFeed);
    }

    /// <summary>Finds the characters of a line, with its line feed.</summary>
    /// <param name="text">The text.</param>
    /// <param name="line">The number of the line, counting from 0.</param>
    /// <returns>The range, or <see cref="CocoaRange.None"/> when the text has no such line.</returns>
    internal static CocoaRange RangeForLine(string text, long line)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (line < 0)
        {
            return CocoaRange.None;
        }

        var start = 0;
        for (var skipped = 0L; skipped < line; skipped++)
        {
            var feed = text.IndexOf(LineFeed, start);
            if (feed < 0)
            {
                return CocoaRange.None;
            }

            start = feed + 1;
        }

        var next = text.IndexOf(LineFeed, start);
        return new((ulong)start, (ulong)((next < 0 ? text.Length : next + 1) - start));
    }

    /// <summary>Gets the characters of a range.</summary>
    /// <param name="text">The text.</param>
    /// <param name="range">The range.</param>
    /// <returns>The characters, or <see langword="null"/> when the range is not inside the text.</returns>
    internal static string? StringForRange(string text, CocoaRange range)
    {
        ArgumentNullException.ThrowIfNull(text);
        return range.Location <= (ulong)text.Length && range.Length <= (ulong)text.Length - range.Location
            ? text.Substring((int)range.Location, (int)range.Length)
            : null;
    }

    /// <summary>Gets the range of the characters that are visible, which for the page text is all of it, as whole lines.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The range.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static CocoaRange VisibleRange(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new(0, (ulong)text.Length);
    }

    /// <summary>Gets the range of the selection, or an empty range at the caret when nothing is selected.</summary>
    /// <param name="text">The element's text.</param>
    /// <returns>The range; an empty range at the start when the text has no caret.</returns>
    internal static CocoaRange SelectedRange(AccessibleText text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.SelectionStart >= 0 && text.SelectionEnd >= text.SelectionStart
            ? new((ulong)text.SelectionStart, (ulong)(text.SelectionEnd - text.SelectionStart))
            : new((ulong)Math.Max(text.CaretOffset, 0), 0);
    }
}
