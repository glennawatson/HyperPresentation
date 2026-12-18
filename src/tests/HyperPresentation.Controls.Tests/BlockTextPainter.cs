// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Text;
using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Controls.Tests;

/// <summary>A stand-in for an app's font: every word is a bar as wide as its letters would be, so layout and colour can be checked.</summary>
internal sealed class BlockTextPainter : ITextPainter
{
    /// <summary>The width of a letter as a share of the text size.</summary>
    private const double LetterShare = 0.55;

    /// <summary>The line height as a share of the text size.</summary>
    private const double LineShare = 1.3;

    /// <summary>The share of the line above a word's bar.</summary>
    private const double BarTop = 0.3;

    /// <summary>The share of the line a word's bar is tall.</summary>
    private const double BarHeight = 0.45;

    /// <summary>The extra width of strong text.</summary>
    private const double StrongShare = 1.1;

    /// <inheritdoc/>
    public int LineHeight(in TextStyle style) => (int)Math.Ceiling(style.Size * LineShare);

    /// <inheritdoc/>
    public double Measure(string text, in TextStyle style) => Measure(text, text.Length, style);

    /// <inheritdoc/>
    public double Measure(string text, int length, in TextStyle style) => Math.Round(length * Letter(style));

    /// <inheritdoc/>
    public double Measure(ReadOnlySpan<char> text, in TextStyle style) => Math.Round(text.Length * Letter(style));

    /// <inheritdoc/>
    public void Draw(IFramePass pass, string text, double x, double top, uint argb, in TextStyle style) => Draw(pass, text.AsSpan(), x, top, argb, style);

    /// <inheritdoc/>
    public void Draw(IFramePass pass, ReadOnlySpan<char> text, double x, double top, uint argb, in TextStyle style)
    {
        var letter = Letter(style);
        var line = LineHeight(style);
        var start = -1;
        for (var i = 0; i <= text.Length; i++)
        {
            var space = i == text.Length || text[i] == ' ';
            if (!space && start < 0)
            {
                start = i;
            }
            else if (space && start >= 0)
            {
                pass.FillRect(new(Math.Round(x + (start * letter)), Math.Round(top + (line * BarTop)), Math.Round((i - start) * letter), Math.Round(line * BarHeight)), argb);
                start = -1;
            }
        }
    }

    /// <summary>Gets the width of one letter.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The width.</returns>
    private static double Letter(in TextStyle style) => style.Size * LetterShare * (style.Weight == TextWeight.Strong ? StrongShare : 1);
}
