// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>
/// The editors a <see cref="PropertyGrid"/> comes with that need nothing said about them. Make a <see cref="NumberPropertyEditor{TValue}"/>
/// for a number, and a <see cref="ParsedPropertyEditor{TValue}"/> for any other value that can be typed.
/// </summary>
public static class PropertyEditors
{
    /// <summary>Gets the editor of one line of text.</summary>
    public static IPropertyEditor<string> Text { get; } = new TextPropertyEditor(TextFieldKind.Text);

    /// <summary>Gets the editor of text of several lines.</summary>
    public static IPropertyEditor<string> MultiLineText { get; } = new TextPropertyEditor(TextFieldKind.MultiLine);

    /// <summary>Gets the editor of a secret, shown as dots.</summary>
    public static IPropertyEditor<string> Password { get; } = new TextPropertyEditor(TextFieldKind.Password);

    /// <summary>Gets the editor of something that is on or off.</summary>
    public static IPropertyEditor<bool> Toggle { get; } = new TogglePropertyEditor();

    /// <summary>Gets the editor of a date, which can be one that may be empty.</summary>
    public static DatePropertyEditor Date { get; } = new();

    /// <summary>Gets the editor of a time of day, which can be one that may be empty.</summary>
    public static TimePropertyEditor Time { get; } = new();

    /// <summary>Makes the editor of one of a few choices.</summary>
    /// <typeparam name="TValue">The type of the choices' values.</typeparam>
    /// <param name="choices">The choices, in the order they are offered.</param>
    /// <returns>The editor.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IPropertyEditor<TValue> Choice<TValue>(params IReadOnlyList<PropertyChoice<TValue>> choices) => new ChoicePropertyEditor<TValue>(choices);
}
