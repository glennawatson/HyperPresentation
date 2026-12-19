// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// The characters a text such as <c>a-z0-9_</c> allows, read once into a lookup: the ASCII characters are bits in two numbers and
/// the rest are found in sorted runs, so asking about a character costs no allocation.
/// </summary>
[DebuggerDisplay("CharacterRanges: {_runs.Length} runs")]
public sealed class CharacterRanges
{
    /// <summary>The number of code points each of the two numbers of ASCII bits holds.</summary>
    internal const int BitsPerNumber = 64;

    /// <summary>The character between the two ends of a run.</summary>
    private const char RangeMark = '-';

    /// <summary>The first code point after ASCII.</summary>
    private const int AfterAscii = 128;

    /// <summary>One bit for each of the code points 0 to 63, set when the code point is allowed.</summary>
    private readonly ulong _lowBits;

    /// <summary>One bit for each of the code points 64 to 127, set when the code point is allowed.</summary>
    private readonly ulong _highBits;

    /// <summary>Every allowed run of code points, in order, with none touching another.</summary>
    private readonly RuneRange[] _runs;

    /// <summary>Initializes a new instance of the <see cref="CharacterRanges"/> class.</summary>
    /// <param name="lowBits">The bits of the code points 0 to 63.</param>
    /// <param name="highBits">The bits of the code points 64 to 127.</param>
    /// <param name="runs">The runs, in order, with none touching another.</param>
    private CharacterRanges(ulong lowBits, ulong highBits, RuneRange[] runs)
    {
        _lowBits = lowBits;
        _highBits = highBits;
        _runs = runs;
    }

    /// <summary>Gets every allowed run of code points, in order, with none touching another.</summary>
    public ReadOnlySpan<RuneRange> Runs => _runs;

    /// <summary>Reads a text of characters and runs into a lookup: <c>a-c</c> is a, b and c, a backslash makes the next character stand for itself, and a dash first or last is a dash.</summary>
    /// <param name="text">The text, such as <c>0-9a-fA-F</c> or <c>0-9\-</c>. A run written backwards, such as <c>z-a</c>, counts as <c>a-z</c>.</param>
    /// <returns>The lookup. A text with no usable characters allows none.</returns>
    public static CharacterRanges Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var runs = new List<RuneRange>(text.Length);
        var at = 0;
        while (at < text.Length)
        {
            var first = CharacterRangeBits.ReadOne(text, ref at);
            if (at + 1 < text.Length && text[at] == RangeMark)
            {
                at++;
                var last = CharacterRangeBits.ReadOne(text, ref at);
                CharacterRangeBits.Add(runs, first, last);
                continue;
            }

            CharacterRangeBits.Add(runs, first, first);
        }

        return Merge(runs);
    }

    /// <summary>Gets whether a character is allowed.</summary>
    /// <param name="character">The character.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(Rune character) => Contains(character.Value);

    /// <summary>Gets whether a code point is allowed.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public bool Contains(int codePoint)
    {
        if (codePoint < BitsPerNumber)
        {
            return codePoint >= 0 && ((_lowBits >> codePoint) & 1) != 0;
        }

        return codePoint < AfterAscii ? ((_highBits >> (codePoint - BitsPerNumber)) & 1) != 0 : Find(codePoint);
    }

    /// <summary>Puts runs in order, joins those that touch or overlap, and sets the bits for the ASCII ones.</summary>
    /// <param name="runs">The runs.</param>
    /// <returns>The lookup.</returns>
    private static CharacterRanges Merge(List<RuneRange> runs)
    {
        runs.Sort(static (a, b) => a.First.CompareTo(b.First));
        var merged = new List<RuneRange>(runs.Count);
        foreach (var run in runs)
        {
            if (merged.Count > 0 && run.First <= merged[^1].Last + 1)
            {
                merged[^1] = new(merged[^1].First, Math.Max(merged[^1].Last, run.Last));
                continue;
            }

            merged.Add(run);
        }

        ulong low = 0;
        ulong high = 0;
        foreach (var run in merged)
        {
            for (var code = run.First; code <= Math.Min(run.Last, AfterAscii - 1); code++)
            {
                low |= CharacterRangeBits.Bit(code, 0);
                high |= CharacterRangeBits.Bit(code, BitsPerNumber);
            }
        }

        return new(low, high, [.. merged]);
    }

    /// <summary>Looks a code point up in the runs by halving them.</summary>
    /// <param name="codePoint">The code point.</param>
    /// <returns><see langword="true"/> when a run holds it.</returns>
    private bool Find(int codePoint)
    {
        var from = 0;
        var to = _runs.Length - 1;
        while (from <= to)
        {
            var middle = from + ((to - from) >> 1);
            var run = _runs[middle];
            if (codePoint < run.First)
            {
                to = middle - 1;
            }
            else if (codePoint > run.Last)
            {
                from = middle + 1;
            }
            else
            {
                return true;
            }
        }

        return false;
    }
}
