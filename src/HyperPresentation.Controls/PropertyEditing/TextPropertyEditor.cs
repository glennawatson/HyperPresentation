// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Edits text in a text field.</summary>
/// <param name="Kind">What the field holds.</param>
[DebuggerDisplay("TextPropertyEditor: {Kind}")]
public sealed record TextPropertyEditor(TextFieldKind Kind) : IPropertyEditor<string>
{
    /// <inheritdoc/>
    public IElement Create(PropertySlot<string> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var property = slot.Property;
        var field = new TextField { Kind = Kind, MaxLength = property.MaxLength, IsReadOnly = property.IsReadOnly };
        slot.Link(value => field.Text = value, field.TextChanged);
        return field;
    }
}
