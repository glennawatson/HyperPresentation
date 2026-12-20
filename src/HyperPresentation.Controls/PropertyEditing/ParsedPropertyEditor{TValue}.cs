// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Edits a value typed as text, read and written as the user's culture does. Text that is no value of the type changes nothing.</summary>
/// <typeparam name="TValue">The type.</typeparam>
public sealed record ParsedPropertyEditor<TValue> : IPropertyEditor<TValue>
    where TValue : IParsable<TValue>
{
    /// <inheritdoc/>
    public IElement Create(PropertySlot<TValue> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var field = new TextField { IsReadOnly = slot.Property.IsReadOnly };
        slot.Link(
            value => field.Text = ValueTexts.Of(value),
            new KeepMapSignal<string, TValue>(
                field.TextChanged,
                static text => TValue.TryParse(text, CultureInfo.CurrentCulture, out _),
                static text => TValue.Parse(text, CultureInfo.CurrentCulture)));
        return field;
    }
}
