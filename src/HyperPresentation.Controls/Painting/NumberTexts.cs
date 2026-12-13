// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Globalization;

namespace HyperPresentation.Controls.Painting;

/// <summary>
/// Keeps the text of the numbers a control draws, such as a pager's page numbers or a stepper's step numbers, so frames that draw
/// the same numbers make no strings. A number not kept is written and takes the place of the one kept longest.
/// </summary>
[DebuggerDisplay("NumberTexts: {Capacity} kept")]
public sealed class NumberTexts
{
    /// <summary>The most numbers kept: more than any control shows at once.</summary>
    private const int MostKept = 64;

    /// <summary>The numbers kept.</summary>
    private readonly int[] _numbers;

    /// <summary>The text of each number kept; <see langword="null"/> where none is kept yet.</summary>
    private readonly string?[] _texts;

    /// <summary>The place the next number not kept takes.</summary>
    private int _next;

    /// <summary>Initializes a new instance of the <see cref="NumberTexts"/> class.</summary>
    /// <param name="capacity">How many numbers to keep; at least one and at most 64.</param>
    public NumberTexts(int capacity)
    {
        var kept = Math.Clamp(capacity, 1, MostKept);
        _numbers = new int[kept];
        _texts = new string?[kept];
    }

    /// <summary>Gets how many numbers are kept.</summary>
    public int Capacity => _numbers.Length;

    /// <summary>Gets the text of a number, written in the current culture, kept for the next frame.</summary>
    /// <param name="number">The number.</param>
    /// <returns>The text.</returns>
    public string Of(int number)
    {
        for (var i = 0; i < _numbers.Length; i++)
        {
            if (_numbers[i] == number && _texts[i] is { } kept)
            {
                return kept;
            }
        }

        var text = number.ToString(CultureInfo.CurrentCulture);
        _numbers[_next] = number;
        _texts[_next] = text;
        _next = (_next + 1) % _numbers.Length;
        return text;
    }
}
