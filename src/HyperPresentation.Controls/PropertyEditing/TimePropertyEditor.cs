// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Edits a time of day with a time picker.</summary>
public sealed record TimePropertyEditor : IPropertyEditor<TimeOnly>, IPropertyEditor<TimeOnly?>
{
    /// <inheritdoc/>
    public IElement Create(PropertySlot<TimeOnly> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var picker = new TimePicker { IsEnabled = !slot.Property.IsReadOnly };
        slot.Link(value => picker.Time = value, picker.TimeChanged);
        return picker;
    }

    /// <inheritdoc/>
    public IElement Create(PropertySlot<TimeOnly?> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var picker = new TimePicker { IsEnabled = !slot.Property.IsReadOnly };
        slot.Link(value => picker.Time = value, new FusedMapSignal<TimeOnly, TimeOnly?>(picker.TimeChanged, static value => value));
        return picker;
    }
}
