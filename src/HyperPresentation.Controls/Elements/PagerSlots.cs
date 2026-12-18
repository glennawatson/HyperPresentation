// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Lays out a pager's slots: the previous arrow, the page numbers shown, gaps for the pages left out, and the next arrow. At most
/// <see cref="Most"/> slots show, so the pager keeps one width whatever the page.
/// </summary>
public static class PagerSlots
{
    /// <summary>The most slots a pager shows: two arrows and seven pages or gaps.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int Most = 9;

    /// <summary>The slot value of the previous arrow.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int Previous = -1;

    /// <summary>The slot value of the next arrow.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int Next = -2;

    /// <summary>The slot value of a gap for pages left out.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int Gap = 0;

    /// <summary>The page numbers shown when every page fits: seven.</summary>
    private const int AllFit = Most - 2;

    /// <summary>The pages shown at each end before a gap: the end page and four beside it make five.</summary>
    private const int EndRun = AllFit - 2;

    /// <summary>Writes the slots for a page: <see cref="Previous"/>, then page numbers from 1 and <see cref="Gap"/>s, then <see cref="Next"/>.</summary>
    /// <param name="page">The current page, from 1.</param>
    /// <param name="count">The number of pages.</param>
    /// <param name="slots">Receives the slots; it holds at least nine.</param>
    /// <returns>The number of slots written.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The slots hold fewer than nine.</exception>
    public static int Fill(int page, int count, Span<int> slots)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(slots.Length, Most, nameof(slots));
        count = Math.Max(count, 0);
        page = Math.Clamp(page, 1, Math.Max(count, 1));
        var written = Put(slots, 0, Previous);
        written = count <= AllFit ? Run(slots, written, 1, count) : Pages(page, count, slots, written);
        return Put(slots, written, Next);
    }

    /// <summary>Writes seven page slots when not every page fits: the first and last pages, the pages around the current one, and gaps.</summary>
    /// <param name="page">The current page.</param>
    /// <param name="count">The number of pages, more than seven.</param>
    /// <param name="slots">The slots.</param>
    /// <param name="written">The slots written so far.</param>
    /// <returns>The slots written after this.</returns>
    private static int Pages(int page, int count, Span<int> slots, int written)
    {
        if (page < EndRun)
        {
            // Near the start: 1 to 5, a gap, the last page.
            written = Run(slots, written, 1, EndRun);
            written = Put(slots, written, Gap);
            return Put(slots, written, count);
        }

        written = Put(slots, written, 1);
        written = Put(slots, written, Gap);
        if (page > count - EndRun + 1)
        {
            // Near the end: the first page, a gap, the last five.
            return Run(slots, written, count - EndRun + 1, count);
        }

        // In the middle: the first page, a gap, the page with one each side, a gap, the last page.
        written = Run(slots, written, page - 1, page + 1);
        written = Put(slots, written, Gap);
        return Put(slots, written, count);
    }

    /// <summary>Writes the pages from one number to another.</summary>
    /// <param name="slots">The slots.</param>
    /// <param name="written">The slots written so far.</param>
    /// <param name="first">The first page.</param>
    /// <param name="last">The last page.</param>
    /// <returns>The slots written after this.</returns>
    private static int Run(Span<int> slots, int written, int first, int last)
    {
        // Counting from the first page, rather than up to the last, cannot wrap past the largest page number.
        var span = last - first;
        for (var step = 0; step <= span; step++)
        {
            written = Put(slots, written, first + step);
        }

        return written;
    }

    /// <summary>Writes one slot.</summary>
    /// <param name="slots">The slots.</param>
    /// <param name="written">The slots written so far.</param>
    /// <param name="value">The slot's value.</param>
    /// <returns>The slots written after this.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private static int Put(Span<int> slots, int written, int value)
    {
        slots[written] = value;
        return written + 1;
    }
}
