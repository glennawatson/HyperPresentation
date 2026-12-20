// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.PropertyEditing;

namespace HyperPresentation.Controls.Tests.PropertySamples;

/// <summary>Makes properties that belong to no object, each keeping its own value.</summary>
internal static class SampleProperties
{
    /// <summary>The number of kinds made: text, a number, a switch, a choice and a view.</summary>
    internal const int Kinds = 5;

    /// <summary>The kind edited as text.</summary>
    internal const int Text = 0;

    /// <summary>The kind edited as a number.</summary>
    internal const int Number = 1;

    /// <summary>The kind edited with a switch.</summary>
    private const int Toggle = 2;

    /// <summary>The kind edited as a choice.</summary>
    private const int Choice = 3;

    /// <summary>Makes numbers that are not whole.</summary>
    private const double Half = 0.5;

    /// <summary>Makes one property.</summary>
    /// <param name="category">The heading it is under.</param>
    /// <param name="name">Its name.</param>
    /// <param name="kind">Its kind, from 0.</param>
    /// <param name="value">Its value as text, and the one choice there always is.</param>
    /// <param name="choices">The other choices.</param>
    /// <param name="isReadOnly">Whether the user cannot change it.</param>
    /// <returns>The property.</returns>
    internal static IPropertyItem Make(string? category, string name, int kind, string value, string[] choices, bool isReadOnly) => kind switch
    {
        Text => Item(category, name, value, isReadOnly, PropertyEditors.Text),
        Number => Item(category, name, value.Length * Half, isReadOnly, new NumberPropertyEditor<double>()),
        Toggle => Item(category, name, value.Length > 1, isReadOnly, PropertyEditors.Toggle),
        Choice => Item(category, name, value, isReadOnly, PropertyEditors.Choice([new(value, value), .. choices.Select(static choice => new PropertyChoice<string>(choice, choice))])),
        _ => Item(category, name, value.Length, true, new ReadOnlyPropertyEditor<int>()),
    };

    /// <summary>Makes a property that keeps its own value.</summary>
    /// <typeparam name="T">The value's type.</typeparam>
    /// <param name="category">The heading it is under.</param>
    /// <param name="name">Its name.</param>
    /// <param name="value">The value it starts with.</param>
    /// <param name="isReadOnly">Whether the user cannot change it.</param>
    /// <param name="editor">Its editor.</param>
    /// <returns>The property.</returns>
    private static PropertyItem<T> Item<T>(string? category, string name, T value, bool isReadOnly, IPropertyEditor<T> editor) =>
        new(name, () => value, isReadOnly ? null : changed => value = changed, editor) { Category = category! };
}
