// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A scroll bar on its own, for content the app moves itself, such as a long list drawn in a canvas. <see cref="Value"/> is where
/// the view starts and <see cref="ViewportSize"/> how much it shows, in the same units as <see cref="Maximum"/>.
/// </summary>
[DebuggerDisplay("ScrollBar {Name}: {Value} of {Maximum}")]
public sealed partial class ScrollBar : IGenerated
{
    /// <summary>The steps a page moves unless the viewport says otherwise.</summary>
    private const double StepsPerPage = 10;

    /// <summary>The whole the bar covers unless told otherwise.</summary>
    private const double DefaultMaximum = 100;

    /// <summary>Signals each move the user makes.</summary>
    private readonly Signal<double> _valueChanged = new();

    /// <summary>Where the view starts.</summary>
    private double _value;

    /// <summary>Gets or sets the size of the whole, at least 0.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double Maximum
    {
        get;
        set
        {
            if (SetPaint(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0))
            {
                _ = SetValue(ref _value, Clamp(_value), nameof(Value));
            }
        }
    } = DefaultMaximum;

    /// <summary>Gets or sets how much of the whole the view shows, at least 0.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double ViewportSize
    {
        get;
        set
        {
            if (SetPaint(ref field, double.IsFinite(value) ? Math.Max(0, value) : 0))
            {
                _ = SetValue(ref _value, Clamp(_value), nameof(Value));
            }
        }
    }

    /// <summary>Gets or sets how far an arrow key moves the view.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double Step
    {
        get;
        set => SetValue(ref field, double.IsFinite(value) && value > 0 ? value : 1);
    } = 1;

    /// <summary>Gets or sets where the view starts, kept from 0 to <see cref="Maximum"/> less <see cref="ViewportSize"/>. Setting it from code signals nothing.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double Value
    {
        get => _value;
        set => SetPaint(ref _value, Clamp(value));
    }

    /// <summary>Gets or sets a value indicating whether the bar runs down rather than across.</summary>
    public bool IsVertical
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets the moves the user makes, with where the view now starts.</summary>
    public IObservable<double> ValueChanged => _valueChanged;

    /// <summary>Gets the furthest the view can start.</summary>
    public double Most => Math.Max(0, Maximum - ViewportSize);

    /// <summary>Gets how far a page moves the view: the viewport, or ten steps when there is none.</summary>
    public double PageStep => ViewportSize > 0 ? ViewportSize : Step * StepsPerPage;

    /// <summary>Gets where the view starts, as a share of the whole.</summary>
    public double StartShare => Maximum > 0 ? _value / Maximum : 0;

    /// <summary>Gets how much of the whole the view shows, as a share, with nothing shown counted as a thumb of no size.</summary>
    public double LengthShare => Maximum > 0 ? Math.Min(1, ViewportSize / Maximum) : 1;

    /// <summary>Gets or sets where on the thumb the pointer took it, as a distance from the thumb's start, while it is dragged.</summary>
    [System.ComponentModel.Browsable(false)]
    public double Grip { get; set; } = double.NaN;

    /// <summary>Moves the view as the user would, and signals when it moved.</summary>
    /// <param name="value">Where the view starts, kept within the bar.</param>
    public void Change(double value)
    {
        if (!IsEnabled || !SetPaint(ref _value, Clamp(value), nameof(Value)))
        {
            return;
        }

        _valueChanged.OnNext(_value);
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _valueChanged.CompleteAndDispose();

    /// <summary>Keeps a start within the bar.</summary>
    /// <param name="value">The start.</param>
    /// <returns>The start kept from 0 to <see cref="Most"/>.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private double Clamp(double value) => Math.Clamp(double.IsFinite(value) ? value : 0, 0, Most);
}
