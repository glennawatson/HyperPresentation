// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A number typed or stepped: a field with arrows at its end. The arrow keys, the page keys and the arrows step it; typed text
/// that reads as a number in range sets it as it is typed, and Enter tidies the text.
/// </summary>
[DebuggerDisplay("NumberBox {Name}: {Value}")]
public sealed partial class NumberBox : IKeyboardElement, IGenerated
{
    /// <summary>The most digits a value shows after the decimal point.</summary>
    /// <remarks>Internal: a public constant is copied into callers.</remarks>
    internal const int MostDecimals = 6;

    /// <summary>The most value when none is set.</summary>
    private const double DefaultMaximum = 100;

    /// <summary>The columns of the box until it is given a width, enough for a number of a few digits.</summary>
    private const int DefaultColumns = 8;

    /// <summary>The steps a page key moves by.</summary>
    private const double StepsPerPage = 10;

    /// <summary>The largest size a minimum can have and still count steps from it exactly: 2 to the power 53.</summary>
    private const double MostExact = 9_007_199_254_740_992;

    /// <summary>How a value is written with each count of digits after the decimal point, up to <see cref="MostDecimals"/>.</summary>
    private static readonly string[] Formats = ["F0", "F1", "F2", "F3", "F4", "F5", "F6"];

    /// <summary>Signals each change the user makes.</summary>
    private readonly Signal<double> _valueChanged = new();

    /// <summary>The value.</summary>
    private double _value;

    /// <summary>Initializes a new instance of the <see cref="NumberBox"/> class.</summary>
    public NumberBox()
    {
        Editor = ElementChanges.Adopt(new TextField { Columns = Columns }, this);
        Editor.Text = Format(_value);
    }

    /// <summary>Gets or sets the least value.</summary>
    public double Minimum
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                Value = _value;
            }
        }
    }

    /// <summary>Gets or sets the most value.</summary>
    public double Maximum
    {
        get;
        set
        {
            if (SetPaint(ref field, value))
            {
                Value = _value;
            }
        }
    } = DefaultMaximum;

    /// <summary>Gets or sets the step of the arrows and arrow keys, which land on whole steps; 0 or less for none. A typed value is kept as it is.</summary>
    public double Step
    {
        get;
        set => SetValue(ref field, value);
    } = 1;

    /// <summary>Gets or sets the digits after the decimal point the value shows with.</summary>
    [Range(0, MostDecimals)]
    public int Decimals
    {
        get;
        set
        {
            if (SetPaint(ref field, Math.Clamp(value, 0, MostDecimals)))
            {
                Editor.Text = Format(_value);
            }
        }
    }

    /// <summary>Gets or sets the width of the box in digits.</summary>
    [Range(1, int.MaxValue)]
    public int Columns
    {
        get;
        set => SetLayout(ref field, Math.Max(1, value));
    } = DefaultColumns;

    /// <summary>Gets or sets the value, kept within the range. Setting it from code signals nothing.</summary>
    public double Value
    {
        get => _value;
        set
        {
            if (SetPaint(ref _value, Clamp(value)) || Editor.Text.Length == 0)
            {
                Editor.Text = Format(_value);
            }
        }
    }

    /// <summary>Gets the changes the user makes, with the new value.</summary>
    public IObservable<double> ValueChanged => _valueChanged;

    /// <summary>Gets the field the number is typed in; it is not in the tree.</summary>
    public TextField Editor { get; }

    /// <summary>Gets the step a page key moves by.</summary>
    public double PageStep => (Step > 0 ? Step : 1) * StepsPerPage;

    /// <summary>Sets the value as the user would, snapped and kept in range, tidies the text and signals.</summary>
    /// <param name="value">The new value.</param>
    public void Change(double value)
    {
        if (!IsEnabled)
        {
            return;
        }

        // Steps count from the minimum, or from 0 when the minimum is too far out to count from without losing the value's digits.
        var anchor = Math.Abs(Minimum) <= MostExact ? Minimum : 0;
        var snapped = Step > 0 ? anchor + (Math.Round((value - anchor) / Step) * Step) : value;
        var changed = SetPaint(ref _value, Clamp(snapped), nameof(Value));
        Editor.Text = Format(_value);
        if (changed)
        {
            _valueChanged.OnNext(_value);
        }
    }

    /// <summary>Reads the typed text: a number in range sets the value at once, without tidying the text being typed.</summary>
    public void ReadTyped()
    {
        if (!double.TryParse(Editor.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out var typed) || typed < Minimum || typed > Maximum)
        {
            return;
        }

        if (SetPaint(ref _value, typed, nameof(Value)))
        {
            _valueChanged.OnNext(_value);
        }
    }

    /// <summary>Takes a value the user typed or a screen reader gave: rounded to the decimals shown and kept in range, but not snapped to a step.</summary>
    /// <param name="value">The value.</param>
    internal void Enter(double value)
    {
        var changed = SetPaint(ref _value, Clamp(Math.Round(value, Decimals)), nameof(Value));
        Editor.Text = Format(_value);
        if (changed)
        {
            _valueChanged.OnNext(_value);
        }
    }

    /// <summary>Completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        Editor.Dispose();
        _valueChanged.CompleteAndDispose();
    }

    /// <summary>Keeps a value within the range.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The value within the range.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private double Clamp(double value) => Math.Clamp(double.IsFinite(value) ? value : Minimum, Minimum, Math.Max(Minimum, Maximum));

    /// <summary>Writes a value as text with the box's decimals.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private string Format(double value) => value.ToString(Formats[Decimals], CultureInfo.CurrentCulture);
}
