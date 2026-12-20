// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>A level chosen along a groove, between a least and a most value, in steps.</summary>
[DebuggerDisplay("Slider {Name}: {Value}")]
public sealed partial class Slider : IGenerated
{
    /// <summary>The steps a page of the slider moves by.</summary>
    private const double StepsPerPage = 10;

    /// <summary>The most value when none is set.</summary>
    private const double DefaultMaximum = 100;

    /// <summary>Signals each change the user makes.</summary>
    private readonly Signal<double> _valueChanged = new();

    /// <summary>The value.</summary>
    private double _value;

    /// <summary>Gets or sets the least value; the value is kept within the new range.</summary>
    public double Minimum
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                _ = SetValue(ref _value, Clamp(_value), nameof(Value));
            }
        }
    }

    /// <summary>Gets or sets the most value; the value is kept within the new range.</summary>
    public double Maximum
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                _ = SetValue(ref _value, Clamp(_value), nameof(Value));
            }
        }
    } = DefaultMaximum;

    /// <summary>Gets or sets the step the arrow keys move by, and that the value snaps to; 0 or less for none.</summary>
    public double Step
    {
        get;
        set => SetValue(ref field, value);
    } = 1;

    /// <summary>Gets or sets the value, kept between the least and the most. Setting it from code signals nothing.</summary>
    public double Value
    {
        get => _value;
        set => SetPaint(ref _value, Clamp(value));
    }

    /// <summary>Gets or sets a value indicating whether the slider runs up, with the least at the bottom, rather than across.</summary>
    public bool IsVertical
    {
        get;
        set => SetLayout(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether a tick marks each step, when there are few enough to read.</summary>
    public bool ShowTicks
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the value as a share of the range, from 0 to 1.</summary>
    public double Fraction => Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;

    /// <summary>Gets the changes the user makes, with the new value.</summary>
    public IObservable<double> ValueChanged => _valueChanged;

    /// <summary>Gets the steps along the range, or 0 when it has no step.</summary>
    public int Steps => Step > 0 && Maximum > Minimum ? (int)Math.Round((Maximum - Minimum) / Step) : 0;

    /// <summary>Gets the step a page key moves by.</summary>
    public double PageStep => Step > 0 ? Step * StepsPerPage : (Maximum - Minimum) / StepsPerPage;

    /// <summary>Sets the value as the user would, snapped to the step, and signals the change.</summary>
    /// <param name="value">The new value.</param>
    public void Change(double value)
    {
        if (!IsEnabled)
        {
            return;
        }

        var snapped = Step > 0 ? Minimum + (Math.Round((value - Minimum) / Step) * Step) : value;
        if (SetPaint(ref _value, Clamp(snapped), nameof(Value)))
        {
            _valueChanged.OnNext(_value);
        }
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Release() => _valueChanged.CompleteAndDispose();

    /// <summary>Keeps a value within the range.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The value within the range.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private double Clamp(double value) => Math.Clamp(double.IsFinite(value) ? value : Minimum, Minimum, Math.Max(Minimum, Maximum));
}
