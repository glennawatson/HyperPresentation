// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Text;

/// <summary>
/// Measures and draws interface text. HyperPresentation carries no font engine: the app passes in its own, which usually keeps each
/// run it has drawn as a cached surface, so the same label costs one placed picture a frame. Text is passed as a string so
/// such a cache can key on it without copying, or as a span of a buffer for text written afresh, such as a read-out.
/// </summary>
public interface ITextPainter
{
    /// <summary>Gets the height of a line of text, from the top of its tallest letter to the bottom of its lowest.</summary>
    /// <param name="style">The style.</param>
    /// <returns>The height in device pixels.</returns>
    int LineHeight(in TextStyle style);

    /// <summary>Measures the width of a run of text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <returns>The width in device pixels.</returns>
    double Measure(string text, in TextStyle style);

    /// <summary>Measures the width of the start of a run of text, as to place a caret after it, without cutting the string.</summary>
    /// <param name="text">The text.</param>
    /// <param name="length">The number of characters measured from the start.</param>
    /// <param name="style">The style.</param>
    /// <returns>The width in device pixels.</returns>
    double Measure(string text, int length, in TextStyle style);

    /// <summary>
    /// Measures the width of a run of text held in a buffer. A painter that keeps runs overrides this to find one without making a string;
    /// the default makes one.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="style">The style.</param>
    /// <returns>The width in device pixels.</returns>
    double Measure(ReadOnlySpan<char> text, in TextStyle style)
    {
        string copy = new(text);
        return Measure(copy, style);
    }

    /// <summary>Draws a run of text.</summary>
    /// <param name="pass">The frame.</param>
    /// <param name="text">The text.</param>
    /// <param name="x">The left edge of the run.</param>
    /// <param name="top">The top of the line.</param>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    /// <param name="style">The style.</param>
    void Draw(IFramePass pass, string text, double x, double top, uint argb, in TextStyle style);

    /// <summary>
    /// Draws a run of text held in a buffer, so text written afresh each time, such as a read-out, costs no string. A painter that keeps
    /// runs overrides this to find one without making a string; the default makes one.
    /// </summary>
    /// <param name="pass">The frame.</param>
    /// <param name="text">The text.</param>
    /// <param name="x">The left edge of the run.</param>
    /// <param name="top">The top of the line.</param>
    /// <param name="argb">The colour as 0xAARRGGBB.</param>
    /// <param name="style">The style.</param>
    void Draw(IFramePass pass, ReadOnlySpan<char> text, double x, double top, uint argb, in TextStyle style)
    {
        string copy = new(text);
        Draw(pass, copy, x, top, argb, style);
    }
}
