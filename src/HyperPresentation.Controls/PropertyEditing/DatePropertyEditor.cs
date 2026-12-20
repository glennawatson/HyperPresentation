// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Edits a date with a date picker.</summary>
public sealed record DatePropertyEditor : IPropertyEditor<DateOnly>, IPropertyEditor<DateOnly?>
{
    /// <inheritdoc/>
    public IElement Create(PropertySlot<DateOnly> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var picker = new DatePicker { IsEnabled = !slot.Property.IsReadOnly };
        slot.Link(value => picker.Date = value, picker.DateChanged);
        return picker;
    }

    /// <inheritdoc/>
    public IElement Create(PropertySlot<DateOnly?> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var picker = new DatePicker { IsEnabled = !slot.Property.IsReadOnly };
        slot.Link(value => picker.Date = value, new FusedMapSignal<DateOnly, DateOnly?>(picker.DateChanged, static value => value));
        return picker;
    }
}
