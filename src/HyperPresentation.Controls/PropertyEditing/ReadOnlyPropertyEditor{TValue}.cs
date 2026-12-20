// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Shows a value as text the user can read and copy but not change.</summary>
/// <typeparam name="TValue">The value's type.</typeparam>
public sealed record ReadOnlyPropertyEditor<TValue> : IPropertyEditor<TValue>
{
    /// <inheritdoc/>
    public IElement Create(PropertySlot<TValue> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var field = new TextField { IsReadOnly = true };
        slot.Link(value => field.Text = ValueTexts.Of(value), ImmutableEmptySignal<TValue>.Instance);
        return field;
    }
}
