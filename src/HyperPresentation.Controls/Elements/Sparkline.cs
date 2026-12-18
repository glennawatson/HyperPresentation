// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Painting;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A tiny chart of one series, a line of text high with no axes or labels, to sit beside a figure or in a row. It is drawn once for the
/// data and size, and a long series is cut to the pixels it has. Screen readers hear its words and a summary, such as "12 to 30, rising".
/// </summary>
[DebuggerDisplay("Sparkline {Name}: {Values.Count} values")]
public sealed partial class Sparkline : IGenerated
{
    /// <summary>The data version the scale and summary were worked out for.</summary>
    private int _fitVersion = -1;

    /// <summary>The values the sparkline spans.</summary>
    private ChartScale _scale = ChartScale.Exact(0, 1);

    /// <summary>The summary for screen readers.</summary>
    private string _summary = string.Empty;

    /// <summary>
    /// Gets or sets the values, left to right. The sparkline reads them where they are: after changing them in place, call
    /// <see cref="Refresh"/> or set a new list. A value that is not a finite number is skipped.
    /// </summary>
    public IReadOnlyList<double> Values
    {
        get;
        set
        {
            if (!SetPaint(ref field, value ?? []))
            {
                return;
            }

            AsSeries = [new(string.Empty, field)];
            Changed();
        }
    } = [];

    /// <summary>Gets or sets what the sparkline shows, for screen readers, such as "Daily visitors".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set
        {
            if (SetPaint(ref field, value ?? string.Empty))
            {
                Changed();
            }
        }
    } = string.Empty;

    /// <summary>Gets or sets the word between the least and the most value in the summary, such as "to".</summary>
    [System.ComponentModel.Localizable(true)]
    public string ToText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "to";

    /// <summary>Gets or sets what the summary says of values that ended higher than they began.</summary>
    [System.ComponentModel.Localizable(true)]
    public string RisingText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "rising";

    /// <summary>Gets or sets what the summary says of values that ended lower than they began.</summary>
    [System.ComponentModel.Localizable(true)]
    public string FallingText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "falling";

    /// <summary>Gets or sets what the summary says of values that ended where they began.</summary>
    [System.ComponentModel.Localizable(true)]
    public string SteadyText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "steady";

    /// <summary>Gets or sets what the summary says when there is no value to show.</summary>
    [System.ComponentModel.Localizable(true)]
    public string NoValuesText
    {
        get;
        set => Reworded(SetPaint(ref field, value ?? string.Empty));
    } = "no values";

    /// <summary>Gets or sets how the values are drawn.</summary>
    public ChartKind Kind
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                Changed();
            }
        }
    }

    /// <summary>Gets the values as the one series the picture is drawn from.</summary>
    public IReadOnlyList<ChartSeries> AsSeries { get; private set; } = [new(string.Empty, [])];

    /// <summary>Gets a number that changes whenever the data, or anything the picture is drawn from, changes.</summary>
    public int Version { get; private set; }

    /// <summary>Gets the picture of the values.</summary>
    public RasterSlot Raster { get; } = new();

    /// <summary>Gets the summary screen readers speak: the words, the span of the values and which way they went.</summary>
    public string Summary
    {
        get
        {
            Fit();
            return _summary;
        }
    }

    /// <summary>Gets the values the sparkline spans, from the least to the most.</summary>
    public ChartScale Scale
    {
        get
        {
            Fit();
            return _scale;
        }
    }

    /// <summary>Draws the sparkline again after the values were changed in place.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Refresh() => Changed();

    /// <summary>Lets the picture go once the element is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => Raster.Dispose();

    /// <summary>Marks the data changed and draws the sparkline again.</summary>
    private void Changed()
    {
        Version++;
        Invalidate(false);
    }

    /// <summary>Works the summary out again after a word of it changed; the picture stays as it is.</summary>
    /// <param name="changed">Whether the word changed.</param>
    private void Reworded(bool changed) => _fitVersion = changed ? -1 : _fitVersion;

    /// <summary>Works out the scale and summary when the data changed.</summary>
    private void Fit()
    {
        if (_fitVersion == Version)
        {
            return;
        }

        var range = ChartGeometry.RangeOf(AsSeries);
        _scale = Kind == ChartKind.Line ? ChartScale.Exact(range.Low, range.High) : ChartScale.Of(range.Low, range.High, double.NaN, double.NaN, true);
        _summary = ChartText.Trend(this);
        _fitVersion = Version;
    }
}
