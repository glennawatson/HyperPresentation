// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Numerics;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Edits a number in a box with buttons. The box shows as many decimal places as the number has, and steps by the last.</summary>
/// <typeparam name="TValue">The number's type, one a <see cref="double"/> holds exactly.</typeparam>
public sealed record NumberPropertyEditor<TValue> : IPropertyEditor<TValue>
    where TValue : struct, INumber<TValue>, IMinMaxValue<TValue>
{
    /// <summary>The base of the decimal places a number steps by.</summary>
    private const double Ten = 10;

    /// <inheritdoc/>
    public IElement Create(PropertySlot<TValue> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var property = slot.Property;
        var box = new NumberBox
        {
            Minimum = Math.Max(property.Minimum, double.CreateSaturating(TValue.MinValue)),
            Maximum = Math.Min(property.Maximum, double.CreateSaturating(TValue.MaxValue)),
            IsEnabled = !property.IsReadOnly,
        };
        slot.Link(value => Show(box, value), new FusedMapSignal<double, TValue>(box.ValueChanged, TValue.CreateSaturating));
        return box;
    }

    /// <summary>Shows a number, with the decimal places it is written with.</summary>
    /// <param name="box">The box.</param>
    /// <param name="value">The number.</param>
    private static void Show(NumberBox box, TValue value)
    {
        box.Decimals = NumberDecimals.DecimalsOf(value.ToString(null, CultureInfo.InvariantCulture));
        box.Step = Math.Pow(Ten, -box.Decimals);
        box.Value = double.CreateSaturating(value);
    }
}
