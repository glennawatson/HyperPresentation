// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;
using HyperPresentation.Core.Layout;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A chart of one or more series as lines, areas or bars, with grid lines, value labels and a title. The picture is drawn once for the
/// data and size and shown every frame after, and a long series is cut to the pixels it has, so a chart of a million values costs no
/// more to show than one of a few hundred. The pointer lights a value and shows it; the keyboard moves between values with the
/// arrow keys (Left and Right along the chart, Up and Down between series) and Home and End. Screen readers get a summary of the data
/// and the value the keyboard is on.
/// </summary>
[DebuggerDisplay("Chart {Name}: {Kind}, {Series.Count} series")]
public sealed partial class Chart : IKeyboardElement, IGenerated
{
    /// <summary>Signals each value the user chooses.</summary>
    private readonly Signal<ChartPoint> _pointChosen = new();

    /// <summary>The data version the derived numbers were worked out for.</summary>
    private int _fitVersion = -1;

    /// <summary>The data version the summary was written for.</summary>
    private int _summaryVersion = -1;

    /// <summary>How many places the series run along.</summary>
    private int _pointCount;

    /// <summary>The least and most of the values.</summary>
    private ChartRange _range = new(double.NaN, double.NaN);

    /// <summary>The summary for screen readers.</summary>
    private string _summary = string.Empty;

    /// <summary>Gets or sets how the series are drawn.</summary>
    public ChartKind Kind
    {
        get;
        set => Changed(SetPaint(ref field, value));
    }

    /// <summary>
    /// Gets or sets the series, each a name and its values. The chart reads the values where they are: after changing them in place, call
    /// <see cref="Refresh"/> or set a new list.
    /// </summary>
    public IReadOnlyList<ChartSeries> Series
    {
        get;
        set => Changed(SetPaint(ref field, value ?? []));
    } = [];

    /// <summary>Gets or sets the text along the bottom, one for each place along the chart; a long list shows only as many as fit.</summary>
    [System.ComponentModel.Localizable(true)]
    public IReadOnlyList<string> Labels
    {
        get;
        set => Changed(SetPaint(ref field, value ?? []));
    } = [];

    /// <summary>Gets or sets the title, shown above the chart and spoken first by screen readers.</summary>
    [System.ComponentModel.Localizable(true)]
    public string Title
    {
        get;
        set => Changed(SetPaint(ref field, value ?? string.Empty));
    } = string.Empty;

    /// <summary>Gets or sets what screen readers hear for a line chart in its summary.</summary>
    [System.ComponentModel.Localizable(true)]
    public string LineText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "line chart";

    /// <summary>Gets or sets what screen readers hear for an area chart in its summary.</summary>
    [System.ComponentModel.Localizable(true)]
    public string AreaText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "area chart";

    /// <summary>Gets or sets what screen readers hear for a bar chart in its summary.</summary>
    [System.ComponentModel.Localizable(true)]
    public string BarText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "bar chart";

    /// <summary>Gets or sets the word after the number of series in the summary, such as "series".</summary>
    [System.ComponentModel.Localizable(true)]
    public string SeriesText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "series";

    /// <summary>Gets or sets the word after the number of values in the summary, such as "values".</summary>
    [System.ComponentModel.Localizable(true)]
    public string ValuesText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "values";

    /// <summary>Gets or sets what the summary says of a series with no values.</summary>
    [System.ComponentModel.Localizable(true)]
    public string NoValuesText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "no values";

    /// <summary>Gets or sets what the read-out of a place with no value says.</summary>
    [System.ComponentModel.Localizable(true)]
    public string NoValueText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "no value";

    /// <summary>Gets or sets the word between the least and the most value of a series in the summary, such as "to".</summary>
    [System.ComponentModel.Localizable(true)]
    public string ToText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "to";

    /// <summary>Gets or sets the value at the bottom of the chart, or NaN to follow the data.</summary>
    public double Minimum
    {
        get;
        set => Changed(SetPaint(ref field, value));
    } = double.NaN;

    /// <summary>Gets or sets the value at the top of the chart, or NaN to follow the data.</summary>
    public double Maximum
    {
        get;
        set => Changed(SetPaint(ref field, value));
    } = double.NaN;

    /// <summary>Gets the value the keyboard or the last press chose, or <see cref="ChartPoint.None"/>. Choosing from code with <see cref="Choose"/> signals too.</summary>
    public ChartPoint Selected { get; private set; } = ChartPoint.None;

    /// <summary>Gets the values the user chooses, with a press or the keyboard.</summary>
    public IObservable<ChartPoint> PointChosen => _pointChosen;

    /// <summary>Gets or sets the value under the pointer, or <see cref="ChartPoint.None"/>.</summary>
    public ChartPoint HoverPoint
    {
        get;
        set => SetValue(ref field, value);
    } = ChartPoint.None;

    /// <summary>Gets a number that changes whenever the data, or anything the picture is drawn from, changes.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the sizes and labels worked out for the current data and text size.</summary>
    public ChartLayout Layout { get; } = new();

    /// <summary>Gets or sets where the plot was last drawn, in the window's device pixels.</summary>
    public LayoutRect Plot
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets or sets the room a line keeps at either end of the plot for its width, as last drawn.</summary>
    public double Edge
    {
        get;
        set => SetValue(ref field, value);
    }

    /// <summary>Gets how many places the series run along: the longest series.</summary>
    public int PointCount
    {
        get
        {
            Fit();
            return _pointCount;
        }
    }

    /// <summary>Gets the summary of the data that screen readers speak.</summary>
    public string Summary
    {
        get
        {
            if (_summaryVersion != Version)
            {
                _summary = ChartText.Summary(this);
                _summaryVersion = Version;
            }

            return _summary;
        }
    }

    /// <summary>Gets the picture of the grid and values.</summary>
    public RasterSlot Raster { get; } = new();

    /// <summary>Gets the read-out of the lit value, kept so drawing again makes no new text.</summary>
    public ReadingCache LitReading { get; } = new();

    /// <summary>Gets the read-out of the chosen value, kept so a screen reader asking every frame makes no new text.</summary>
    public ReadingCache ChosenReading { get; } = new();

    /// <summary>Gets the least and most of the values that are finite.</summary>
    public ChartRange DataRange
    {
        get
        {
            Fit();
            return _range;
        }
    }

    /// <summary>Draws the chart again after the values in a series were changed in place.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Refresh() => Changed(true);

    /// <summary>Chooses a value as the user would: lights it and signals it. Nothing happens for a value the chart does not hold.</summary>
    /// <param name="series">The place of the series, from 0.</param>
    /// <param name="index">The place of the value in the series, from 0.</param>
    public void Choose(int series, int index)
    {
        var point = new ChartPoint(series, index);
        if (!IsEnabled || !Holds(point) || point == Selected)
        {
            return;
        }

        Selected = point;
        Invalidate(false);
        _pointChosen.OnNext(point);
    }

    /// <summary>Gets whether a point is a value of the chart: its series exists and its place is along the chart.</summary>
    /// <param name="point">The point.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public bool Holds(ChartPoint point) => (uint)point.Series < (uint)Series.Count && (uint)point.Index < (uint)PointCount;

    /// <summary>Completes the element's change signals and lets the picture go once it is disposed.</summary>
    private void Release()
    {
        _pointChosen.CompleteAndDispose();
        Raster.Dispose();
    }

    /// <summary>Makes the summary and read-outs again after a word of them changed; the picture stays as it is.</summary>
    /// <param name="changed">Whether the word changed.</param>
    private void Reworded(bool changed)
    {
        if (!changed)
        {
            return;
        }

        _summaryVersion = -1;
        LitReading.Reset();
        ChosenReading.Reset();
    }

    /// <summary>Marks the data changed, so the picture, labels and summary are made again, and drops a chosen value the data no longer holds.</summary>
    /// <param name="changed">Whether a setting changed.</param>
    private void Changed(bool changed)
    {
        if (!changed)
        {
            return;
        }

        Version++;
        Selected = Holds(Selected) ? Selected : ChartPoint.None;
        HoverPoint = Holds(HoverPoint) ? HoverPoint : ChartPoint.None;
        Invalidate(false);
    }

    /// <summary>Works out the longest series and the range of the values when the data changed.</summary>
    private void Fit()
    {
        if (_fitVersion == Version)
        {
            return;
        }

        _pointCount = ChartGeometry.PointCount(Series);
        _range = ChartGeometry.RangeOf(Series);
        _fitVersion = Version;
    }
}
