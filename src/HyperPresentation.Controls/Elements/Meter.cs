// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A level within a range, such as storage used or reading time left, as a thick bar that is green, then amber from
/// <see cref="Warning"/>, then red from <see cref="Critical"/>. Unlike a progress bar it measures a quantity, not work.
/// </summary>
[DebuggerDisplay("Meter {Name}: {Value} of {Maximum}")]
public sealed partial class Meter : IGenerated
{
    /// <summary>Gets or sets the level, kept between 0 and the most.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double Value
    {
        get;
        set => SetPaint(ref field, Math.Clamp(double.IsFinite(value) ? value : 0, 0, Maximum));
    }

    /// <summary>Gets or sets the most the level reaches; a lower most pulls the level down to it.</summary>
    [Range(0.0, double.PositiveInfinity)]
    public double Maximum
    {
        get;
        set
        {
            _ = SetPaint(ref field, double.IsFinite(value) && value > 0 ? value : 1);
            Value = Math.Min(Value, field);
        }
    } = 1;

    /// <summary>Gets or sets the level from which the meter shows amber, or NaN for never.</summary>
    public double Warning
    {
        get;
        set => SetPaint(ref field, value);
    } = double.NaN;

    /// <summary>Gets or sets the level from which the meter shows red, or NaN for never.</summary>
    public double Critical
    {
        get;
        set => SetPaint(ref field, value);
    } = double.NaN;

    /// <summary>Gets or sets what the meter measures, for screen readers, such as "Storage used".</summary>
    [System.ComponentModel.Localizable(true)]
    public string Text
    {
        get;
        set => SetPaint(ref field, value ?? string.Empty);
    } = string.Empty;

    /// <summary>Gets the level as a share of the most, from 0 to 1.</summary>
    public double Fraction => Value / Maximum;
}
