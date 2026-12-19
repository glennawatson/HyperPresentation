// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;
using System.Text;

namespace HyperPresentation.Controls.Elements;

/// <summary>Reads and sets the characters a range allows.</summary>
internal static class CharacterRangeBits
{
    /// <summary>The character that makes the next character stand for itself.</summary>
    private const char Escape = '\\';

    /// <summary>Reads the character at a place, which a backslash before it makes plain, and steps past it.</summary>
    /// <param name="text">The text.</param>
    /// <param name="at">The place; moved past the character.</param>
    /// <returns>The code point, or -1 for a surrogate that has no partner.</returns>
    internal static int ReadOne(string text, ref int at)
    {
        if (text[at] == Escape && at + 1 < text.Length)
        {
            at++;
        }

        var status = Rune.DecodeFromUtf16(text.AsSpan(at), out var rune, out var used);
        at += used;
        return status == OperationStatus.Done ? rune.Value : -1;
    }

    /// <summary>Adds a run with its ends in order, leaving out one that has an end that is not a character.</summary>
    /// <param name="runs">The runs.</param>
    /// <param name="first">One end, or -1.</param>
    /// <param name="last">The other end, or -1.</param>
    internal static void Add(List<RuneRange> runs, int first, int last)
    {
        if (first >= 0 && last >= 0)
        {
            runs.Add(new(Math.Min(first, last), Math.Max(first, last)));
        }
    }

    /// <summary>Makes the bit of a code point in the number that holds the code points from a first one.</summary>
    /// <param name="code">The code point.</param>
    /// <param name="first">The first code point the number holds.</param>
    /// <returns>The bit, or 0 when the number does not hold the code point.</returns>
    internal static ulong Bit(int code, int first) => code >= first && code < first + CharacterRanges.BitsPerNumber ? 1UL << (code - first) : 0;
}
