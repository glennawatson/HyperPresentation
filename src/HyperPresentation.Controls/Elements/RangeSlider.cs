// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A span chosen along a groove with two handles, as for a page range or a price filter: the lower handle never passes the upper.
/// The keyboard moves one handle at a time; Tab goes from the lower handle to the upper before it leaves the control, and Shift+Tab back.
/// </summary>
[DebuggerDisplay("RangeSlider {Name}: {Lower} to {Upper}")]
public sealed partial class RangeSlider : IKeyboardElement, IGenerated
{
    /// <summary>The steps a page of the slider moves by.</summary>
    private const double StepsPerPage = 10;

    /// <summary>The most value when none is set.</summary>
    private const double DefaultMaximum = 100;

    /// <summary>Signals each change the user makes to the lower end.</summary>
    private readonly Signal<double> _lowerChanged = new();

    /// <summary>Signals each change the user makes to the upper end.</summary>
    private readonly Signal<double> _upperChanged = new();

    /// <summary>The lower end.</summary>
    private double _lower;

    /// <summary>The upper end.</summary>
    private double _upper = DefaultMaximum;

    /// <summary>Gets or sets the least value; both ends are kept within the new range.</summary>
    public double Minimum
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                KeepInRange();
            }
        }
    }

    /// <summary>Gets or sets the most value; both ends are kept within the new range.</summary>
    public double Maximum
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                KeepInRange();
            }
        }
    } = DefaultMaximum;

    /// <summary>Gets or sets the step the arrow keys move by, and that the ends snap to; 0 or less for none.</summary>
    public double Step
    {
        get;
        set => SetValue(ref field, value);
    } = 1;

    /// <summary>Gets or sets the lower end, kept between the least value and the upper end. Setting it from code signals nothing.</summary>
    public double Lower
    {
        get => _lower;
        set => SetPaint(ref _lower, Math.Min(Clamp(value), _upper));
    }

    /// <summary>Gets or sets the upper end, kept between the lower end and the most value. Setting it from code signals nothing.</summary>
    public double Upper
    {
        get => _upper;
        set => SetPaint(ref _upper, Math.Max(Clamp(value), _lower));
    }

    /// <summary>Gets or sets a value indicating whether a tick marks each step, when there are few enough to read.</summary>
    public bool ShowTicks
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets or sets a value indicating whether the keyboard moves the upper handle rather than the lower.</summary>
    public bool IsUpperActive
    {
        get;
        set => SetPaint(ref field, value);
    }

    /// <summary>Gets the changes the user makes to the lower end.</summary>
    public IObservable<double> LowerChanged => _lowerChanged;

    /// <summary>Gets the changes the user makes to the upper end.</summary>
    public IObservable<double> UpperChanged => _upperChanged;

    /// <summary>Gets the lower end as a share of the range, from 0 to 1.</summary>
    public double LowerFraction => FractionOf(_lower);

    /// <summary>Gets the upper end as a share of the range, from 0 to 1.</summary>
    public double UpperFraction => FractionOf(_upper);

    /// <summary>Gets the value of the handle the keyboard moves.</summary>
    public double ActiveValue => IsUpperActive ? _upper : _lower;

    /// <summary>Gets the steps along the range, or 0 when it has no step.</summary>
    public int Steps => Step > 0 && Maximum > Minimum ? (int)Math.Round((Maximum - Minimum) / Step) : 0;

    /// <summary>Gets the step a page key moves by.</summary>
    public double PageStep => Step > 0 ? Step * StepsPerPage : (Maximum - Minimum) / StepsPerPage;

    /// <summary>Gets or sets the handle under the pointer: 0 for the lower, 1 for the upper, -1 for neither.</summary>
    [System.ComponentModel.Browsable(false)]
    public int HoverHandle { get; set; } = -1;

    /// <summary>Moves the handle the keyboard is on as the user would, snapped to the step, never past the other handle, and signals the change.</summary>
    /// <param name="value">The new value.</param>
    public void Change(double value)
    {
        if (!IsEnabled)
        {
            return;
        }

        var snapped = Clamp(Step > 0 ? Minimum + (Math.Round((value - Minimum) / Step) * Step) : value);
        if (IsUpperActive)
        {
            if (SetPaint(ref _upper, Math.Max(snapped, _lower), nameof(Upper)))
            {
                _upperChanged.OnNext(_upper);
            }

            return;
        }

        if (SetPaint(ref _lower, Math.Min(snapped, _upper), nameof(Lower)))
        {
            _lowerChanged.OnNext(_lower);
        }
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _lowerChanged.CompleteAndDispose();
        _upperChanged.CompleteAndDispose();
    }

    /// <summary>Keeps both ends within a changed range, the lower first so it never passes the upper.</summary>
    private void KeepInRange()
    {
        _ = SetValue(ref _upper, Clamp(_upper), nameof(Upper));
        _ = SetValue(ref _lower, Math.Min(Clamp(_lower), _upper), nameof(Lower));
    }

    /// <summary>Gets a value as a share of the range.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The share, from 0 to 1; 0 when the range is empty.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private double FractionOf(double value) => Maximum > Minimum ? (value - Minimum) / (Maximum - Minimum) : 0;

    /// <summary>Keeps a value within the range.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The value within the range.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private double Clamp(double value) => Math.Clamp(double.IsFinite(value) ? value : Minimum, Minimum, Math.Max(Minimum, Maximum));
}
