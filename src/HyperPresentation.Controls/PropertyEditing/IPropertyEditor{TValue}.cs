// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>
/// Makes the control a <see cref="PropertyGrid"/> edits a property with. Implement it for an editor of your own, then add it to
/// <see cref="PropertyGrid.Editors"/>, or name it on the property with <see cref="System.ComponentModel.EditorAttribute"/>.
/// </summary>
/// <typeparam name="TValue">The type of the values it edits.</typeparam>
public interface IPropertyEditor<TValue>
{
    /// <summary>Makes the editor for one property. The grid disposes it when it shows other properties.</summary>
    /// <param name="slot">The property, and what keeps the editor in step with it.</param>
    /// <returns>The editor.</returns>
    IElement Create(PropertySlot<TValue> slot);
}
