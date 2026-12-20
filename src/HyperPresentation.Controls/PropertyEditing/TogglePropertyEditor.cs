// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Edits something that is on or off with a switch.</summary>
public sealed record TogglePropertyEditor : IPropertyEditor<bool>
{
    /// <inheritdoc/>
    public IElement Create(PropertySlot<bool> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var toggle = new Switch { IsEnabled = !slot.Property.IsReadOnly };
        slot.Link(value => toggle.IsOn = value, toggle.IsOnChanged);
        return toggle;
    }
}
