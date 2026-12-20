// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>
/// The editors an app gives a <see cref="PropertyGrid"/>: one for every property of a type, or one for the property of a name, which comes
/// first. Add the editors, then give the set to <see cref="PropertyGrid.Editors"/>. One set can serve many grids.
/// </summary>
[DebuggerDisplay("PropertyEditorSet: {_byType.Count} types, {_byName.Count} properties")]
public sealed class PropertyEditorSet
{
    /// <summary>The editors for every property of a type.</summary>
    private readonly Dictionary<Type, object> _byType = [];

    /// <summary>The editors for one property.</summary>
    private readonly Dictionary<string, object> _byName = [with(StringComparer.Ordinal)];

    /// <summary>Uses an editor for every property of a type.</summary>
    /// <typeparam name="TValue">The type of the properties' values.</typeparam>
    /// <param name="editor">The editor.</param>
    /// <returns>This set, so calls can be chained.</returns>
    public PropertyEditorSet Add<TValue>(IPropertyEditor<TValue> editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        _byType[typeof(TValue)] = editor;
        return this;
    }

    /// <summary>Uses a function to make the editor of every property of a type.</summary>
    /// <typeparam name="TValue">The type of the properties' values.</typeparam>
    /// <param name="create">Makes the editor.</param>
    /// <returns>This set, so calls can be chained.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PropertyEditorSet Add<TValue>(Func<PropertySlot<TValue>, IElement> create) => Add(new MadePropertyEditor<TValue>(create));

    /// <summary>Uses an editor for the property of a name.</summary>
    /// <typeparam name="TValue">The type of the property's value.</typeparam>
    /// <param name="propertyName">The property's name in code.</param>
    /// <param name="editor">The editor.</param>
    /// <returns>This set, so calls can be chained.</returns>
    public PropertyEditorSet Add<TValue>([StringLength(int.MaxValue, MinimumLength = 1)] string propertyName, IPropertyEditor<TValue> editor)
    {
        ArgumentException.ThrowIfNullOrEmpty(propertyName);
        ArgumentNullException.ThrowIfNull(editor);
        _byName[propertyName] = editor;
        return this;
    }

    /// <summary>Uses a function to make the editor of the property of a name.</summary>
    /// <typeparam name="TValue">The type of the property's value.</typeparam>
    /// <param name="propertyName">The property's name in code.</param>
    /// <param name="create">Makes the editor.</param>
    /// <returns>This set, so calls can be chained.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public PropertyEditorSet Add<TValue>([StringLength(int.MaxValue, MinimumLength = 1)] string propertyName, Func<PropertySlot<TValue>, IElement> create) =>
        Add(propertyName, new MadePropertyEditor<TValue>(create));

    /// <summary>Finds the editor for a property: the one added for its name when it takes the property's type, then the one for its type.</summary>
    /// <typeparam name="TValue">The type of the property's value.</typeparam>
    /// <param name="property">The property.</param>
    /// <returns>The editor, or <see langword="null"/> when none was added for it.</returns>
    public IPropertyEditor<TValue>? Find<TValue>(PropertyItem<TValue> property)
    {
        ArgumentNullException.ThrowIfNull(property);
        return _byName.TryGetValue(property.Name, out var named) && named is IPropertyEditor<TValue> found
            ? found
            : (IPropertyEditor<TValue>?)_byType.GetValueOrDefault(typeof(TValue));
    }
}
