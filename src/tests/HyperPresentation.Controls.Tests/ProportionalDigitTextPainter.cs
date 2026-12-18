// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>A stand-in for an app's font whose digits are not all as wide, so a clock's width changes with its digits unless a label keeps it.</summary>
internal sealed class ProportionalDigitTextPainter : ITextPainter
{
    /// <summary>The width of a character that is not a digit.</summary>
    private const double OtherWidth = 4;

    /// <summary>The width of the narrowest digit.</summary>
    private const double NarrowestDigit = 3;

    /// <summary>The number of different widths the digits take.</summary>
    private const int DigitWidths = 5;

    /// <summary>The step that spreads the digits over the widths.</summary>
    private const int DigitStep = 3;

    /// <summary>The height of a line.</summary>
    private const int Line = 16;

    /// <summary>The height of the bar that stands for a run of text.</summary>
    private const int BarHeight = 8;

    /// <inheritdoc/>
    public int LineHeight(in TextStyle style) => Line;

    /// <inheritdoc/>
    public double Measure(string text, in TextStyle style) => Measure(text, text.Length, style);

    /// <inheritdoc/>
    public double Measure(string text, int length, in TextStyle style)
    {
        var width = 0.0;
        for (var i = 0; i < length; i++)
        {
            width += WidthOf(text[i]);
        }

        return width;
    }

    /// <inheritdoc/>
    public void Draw(IFramePass pass, string text, double x, double top, uint argb, in TextStyle style) =>
        pass.FillRect(new(x, top, Measure(text, style), BarHeight), argb);

    /// <summary>Gets the width of a character: digits take different widths, anything else the same.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The width.</returns>
    private static double WidthOf(char character) =>
        char.IsAsciiDigit(character) ? NarrowestDigit + ((character - '0') * DigitStep % DigitWidths) : OtherWidth;
}
