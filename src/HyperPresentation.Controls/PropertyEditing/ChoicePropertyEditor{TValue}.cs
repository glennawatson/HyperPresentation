// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>Edits one of a few choices with a combo box.</summary>
/// <typeparam name="TValue">The type of the choices' values.</typeparam>
[DebuggerDisplay("ChoicePropertyEditor: {Choices.Count} choices")]
public sealed class ChoicePropertyEditor<TValue> : IPropertyEditor<TValue>
{
    /// <summary>The choices as they are shown.</summary>
    private readonly string[] _texts;

    /// <summary>Initializes a new instance of the <see cref="ChoicePropertyEditor{TValue}"/> class.</summary>
    /// <param name="choices">The choices, in the order they are offered.</param>
    public ChoicePropertyEditor(IReadOnlyList<PropertyChoice<TValue>> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);
        Choices = choices;
        _texts = new string[choices.Count];
        for (var i = 0; i < _texts.Length; i++)
        {
            _texts[i] = choices[i].Text;
        }
    }

    /// <summary>Gets the choices, in the order they are offered.</summary>
    public IReadOnlyList<PropertyChoice<TValue>> Choices { get; }

    /// <inheritdoc/>
    public IElement Create(PropertySlot<TValue> slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        var combo = new ComboBox { Items = _texts, IsEnabled = !slot.Property.IsReadOnly };
        slot.Link(value => combo.SelectedIndex = IndexOf(value), new FusedMapSignal<int, TValue>(combo.SelectedIndexChanged, index => Choices[index].Value));
        return combo;
    }

    /// <summary>Finds the place of a value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>Its place, or -1 for a value that is none of the choices.</returns>
    private int IndexOf(TValue value)
    {
        for (var i = 0; i < Choices.Count; i++)
        {
            if (EqualityComparer<TValue>.Default.Equals(Choices[i].Value, value))
            {
                return i;
            }
        }

        return -1;
    }
}
