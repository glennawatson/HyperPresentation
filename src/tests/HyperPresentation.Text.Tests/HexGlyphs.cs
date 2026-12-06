// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Text.Shaping;

namespace HyperPresentation.Text.Tests;

/// <summary>Runs a shaping step on a buffer of glyphs that are written as the hexadecimal code points they came from.</summary>
internal static class HexGlyphs
{
    /// <summary>Fills a buffer, runs a step on it and writes what is left.</summary>
    /// <param name="hex">The code points in hexadecimal, separated by spaces.</param>
    /// <param name="step">The step to run on the buffer.</param>
    /// <returns>The code points after the step, in hexadecimal and separated by spaces.</returns>
    internal static string Apply(string hex, Action<GlyphBuffer> step)
    {
        var points = hex.Split(' ').Select(static word => int.Parse(word, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToArray();
        var buffer = new GlyphBuffer(points.Length);
        for (var i = 0; i < points.Length; i++)
        {
            buffer.Add(new(i, i, points[i]));
        }

        step(buffer);

        var result = new List<string>();
        foreach (var item in buffer.Items)
        {
            result.Add(item.CodePoint.ToString("X4", CultureInfo.InvariantCulture));
        }

        return string.Join(' ', result);
    }
}
