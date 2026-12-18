// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Keeps the read-out of one value of a <see cref="Chart"/> in a buffer until the value or the chart's data changes, so asking for it
/// every frame writes nothing, and showing a new value writes into the buffer instead of making a string.
/// </summary>
[DebuggerDisplay("ReadingCache: {_point} {_length} characters")]
public sealed class ReadingCache
{
    /// <summary>The room the buffer starts with.</summary>
    private const int FirstRoom = 128;

    /// <summary>How many times larger the buffer grows when a read-out does not fit.</summary>
    private const int Growth = 2;

    /// <summary>The read-out's characters.</summary>
    private char[] _chars = [];

    /// <summary>How many of the characters are the read-out.</summary>
    private int _length;

    /// <summary>The value the read-out was written for.</summary>
    private ChartPoint _point = ChartPoint.None;

    /// <summary>The data version the read-out was written for.</summary>
    private int _version = -1;

    /// <summary>The read-out as a string, made when a screen reader asks and kept until the read-out changes.</summary>
    private string? _text;

    /// <summary>Gets the read-out of a value as characters in the buffer, written again only when the value or the chart's data changed.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="point">The value.</param>
    /// <returns>The read-out, empty when the point is not a value of the chart; valid until the next call.</returns>
    public ReadOnlySpan<char> Characters(Chart chart, ChartPoint point)
    {
        Write(chart, point);
        return _chars.AsSpan(0, _length);
    }

    /// <summary>Gets the read-out of a value as a string, made again only when the value or the chart's data changed.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="point">The value.</param>
    /// <returns>The read-out, or empty when the point is not a value of the chart.</returns>
    public string Text(Chart chart, ChartPoint point)
    {
        Write(chart, point);
        return _text ??= new(_chars, 0, _length);
    }

    /// <summary>Forgets the read-out, so the next call writes it again, as when a word it is made of changed.</summary>
    public void Reset() => _version = -1;

    /// <summary>Writes the read-out into the buffer unless it already holds it.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="point">The value.</param>
    private void Write(Chart chart, ChartPoint point)
    {
        if (_point == point && _version == chart.Version)
        {
            return;
        }

        _text = null;
        _point = point;
        _version = chart.Version;
        while (!ChartText.TryWrite(chart, point, _chars, out _length))
        {
            _chars = new char[Math.Max(FirstRoom, _chars.Length * Growth)];
        }
    }
}
