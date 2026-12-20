// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.PropertyEditing;

namespace HyperPresentation.Controls.Tests.PropertySamples;

/// <summary>Edits a number as stars, as an app's own editor does.</summary>
public sealed class StarsEditor : IPropertyEditor<int>
{
    /// <inheritdoc/>
    public IElement Create(PropertySlot<int> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var stars = new Rating { Maximum = (int)slot.Property.Maximum, IsReadOnly = slot.Property.IsReadOnly };
        slot.Link(value => stars.Value = value, stars.ValueChanged);
        return stars;
    }
}
