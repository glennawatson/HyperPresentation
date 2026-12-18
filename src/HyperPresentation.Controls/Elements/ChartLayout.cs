// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// What a <see cref="Chart"/> works out from its data and the text size, and keeps until either changes: the scale, the value labels
/// down the side with their widths, and how wide the labels along the bottom are. A frame that changes neither measures and formats nothing.
/// </summary>
[DebuggerDisplay("ChartLayout: {Scale}, {YLabels.Length} labels")]
public sealed class ChartLayout
{
    /// <summary>The most bottom labels measured, taken evenly along the chart, to find the widest.</summary>
    private const int MostMeasured = 64;

    /// <summary>Gets the data version the layout was worked out for.</summary>
    public int Version { get; private set; } = -1;

    /// <summary>Gets the text size the layout was worked out for.</summary>
    public int TextSize { get; private set; } = -1;

    /// <summary>Gets the text of the label at each grid line, from the bottom.</summary>
    public string[] YLabels { get; private set; } = [];

    /// <summary>Gets the width of each of <see cref="YLabels"/>.</summary>
    public double[] YWidths { get; private set; } = [];

    /// <summary>Gets the width of the widest of <see cref="YLabels"/>.</summary>
    public double YWidest { get; private set; }

    /// <summary>Gets the width of the widest label along the bottom, found from an even sample.</summary>
    public double XWidest { get; private set; }

    /// <summary>Gets the values the chart spans.</summary>
    public ChartScale Scale { get; private set; }

    /// <summary>Works the layout out again when the chart's data or the text size changed.</summary>
    /// <param name="chart">The chart.</param>
    /// <param name="look">The look.</param>
    public void Update(Chart chart, ControlLook look)
    {
        ArgumentNullException.ThrowIfNull(chart);
        ArgumentNullException.ThrowIfNull(look);
        var size = look.Metrics.TextSize;
        if (Version == chart.Version && TextSize == size)
        {
            return;
        }

        var range = chart.DataRange;
        var scale = ChartScale.Of(range.Low, range.High, chart.Minimum, chart.Maximum, chart.Kind != ChartKind.Line);
        var style = look.Body;

        // Data changed in place often leaves the scale alone; the labels and their widths then stay as they were.
        if (scale != Scale || TextSize != size)
        {
            Scale = scale;
            LabelTicks(look, style);
        }

        XWidest = 0;
        var labels = chart.Labels;
        var every = Math.Max(1, labels.Count / MostMeasured);
        for (var i = 0; i < labels.Count; i += every)
        {
            XWidest = Math.Max(XWidest, look.Text.Measure(labels[i], style));
        }

        Version = chart.Version;
        TextSize = size;
    }

    /// <summary>Writes and measures the label of each grid line of the scale.</summary>
    /// <param name="look">The look.</param>
    /// <param name="style">The text style of the labels.</param>
    private void LabelTicks(ControlLook look, TextStyle style)
    {
        var ticks = Scale.TickCount;
        YLabels = new string[ticks];
        YWidths = new double[ticks];
        YWidest = 0;
        for (var tick = 0; tick < ticks; tick++)
        {
            YLabels[tick] = ChartText.Number(Scale.ValueOfTick(tick));
            YWidths[tick] = look.Text.Measure(YLabels[tick], style);
            YWidest = Math.Max(YWidest, YWidths[tick]);
        }
    }
}
