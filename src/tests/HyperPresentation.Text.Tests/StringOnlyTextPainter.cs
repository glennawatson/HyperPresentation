// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Windowing.Rendering;

namespace HyperPresentation.Text.Tests;

/// <summary>A painter that knows only strings, so the span overloads it is not given are the ones the interface supplies.</summary>
internal sealed class StringOnlyTextPainter : ITextPainter
{
    /// <summary>Gets the text last measured.</summary>
    internal string Measured { get; private set; } = string.Empty;

    /// <summary>Gets the text last drawn.</summary>
    internal string Drawn { get; private set; } = string.Empty;

    /// <inheritdoc/>
    public int LineHeight(in TextStyle style) => style.Size;

    /// <inheritdoc/>
    public double Measure(string text, in TextStyle style)
    {
        Measured = text;
        return text.Length;
    }

    /// <inheritdoc/>
    public double Measure(string text, int length, in TextStyle style) => length;

    /// <inheritdoc/>
    public void Draw(IFramePass pass, string text, double x, double top, uint argb, in TextStyle style) => Drawn = text;
}
