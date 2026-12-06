// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Text.Fonts;

namespace HyperPresentation.Text.Tests;

/// <summary>Records every outline command a glyph sends, as short text lines.</summary>
internal sealed class RecordingOutlineSink : IGlyphOutlineSink
{
    /// <summary>Gets the recorded commands, one text line each.</summary>
    internal List<string> Events { get; } = [];

    /// <inheritdoc/>
    public void MoveTo(float x, float y) => Events.Add(Format('M', x, y));

    /// <inheritdoc/>
    public void LineTo(float x, float y) => Events.Add(Format('L', x, y));

    /// <inheritdoc/>
    public void QuadraticTo(float controlX, float controlY, float x, float y) =>
        Events.Add(Format('Q', controlX, controlY, x, y));

    /// <inheritdoc/>
    public void CubicTo(float control1X, float control1Y, float control2X, float control2Y, float x, float y) =>
        Events.Add(Format('C', control1X, control1Y, control2X, control2Y, x, y));

    /// <inheritdoc/>
    public void Close() => Events.Add("Z");

    /// <summary>Formats one command.</summary>
    /// <param name="code">The command letter.</param>
    /// <param name="values">The coordinates.</param>
    /// <returns>The text line.</returns>
    private static string Format(char code, params float[] values) =>
        $"{code} {string.Join(' ', values.Select(static value => value.ToString("0.###", CultureInfo.InvariantCulture)))}";
}
