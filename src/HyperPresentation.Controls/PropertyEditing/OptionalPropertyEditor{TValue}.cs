// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Edits a value that can be empty, typed as text. Empty text clears the property, and text that is no value changes nothing.</summary>
/// <typeparam name="TValue">The type of the value when there is one.</typeparam>
public sealed record OptionalPropertyEditor<TValue> : IPropertyEditor<TValue?>
    where TValue : struct, IParsable<TValue>
{
    /// <inheritdoc/>
    public IElement Create(PropertySlot<TValue?> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var field = new TextField { IsReadOnly = slot.Property.IsReadOnly };
        slot.Link(
            value => field.Text = ValueTexts.Of(value),
            new KeepMapSignal<string, TValue?>(
                field.TextChanged,
                static text => text.Length == 0 || TValue.TryParse(text, CultureInfo.CurrentCulture, out _),
                static text => text.Length == 0 ? null : TValue.Parse(text, CultureInfo.CurrentCulture)));
        return field;
    }
}
