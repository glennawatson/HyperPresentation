// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>The place of one property's editor in a <see cref="PropertyGrid"/>, which keeps the editor and the property in step.</summary>
/// <typeparam name="TValue">The type of the property's value.</typeparam>
[DebuggerDisplay("PropertySlot: {Property.Name}")]
public sealed class PropertySlot<TValue>
{
    /// <summary>Told of the property after each edit.</summary>
    private readonly IObserver<IPropertyItem> _edited;

    /// <summary>What keeps the editor and the property in step, ended with the editor.</summary>
    private readonly MultipleDisposable _links;

    /// <summary>Whether an edit is being written, so that the editor is not given back the value it just gave.</summary>
    private bool _writing;

    /// <summary>Initializes a new instance of the <see cref="PropertySlot{TValue}"/> class.</summary>
    /// <param name="property">The property.</param>
    /// <param name="edited">Told of the property after each edit.</param>
    /// <param name="links">Takes what keeps the editor and the property in step.</param>
    public PropertySlot(PropertyItem<TValue> property, IObserver<IPropertyItem> edited, MultipleDisposable links)
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(edited);
        ArgumentNullException.ThrowIfNull(links);
        Property = property;
        _edited = edited;
        _links = links;
    }

    /// <summary>Gets the property.</summary>
    public PropertyItem<TValue> Property { get; }

    /// <summary>
    /// Shows the property's value in an editor now and whenever it changes, and writes each edit to the property. When the property
    /// keeps another value than the one it was given, as one held in a range does, the editor shows that one.
    /// </summary>
    /// <param name="show">Shows a value in the editor.</param>
    /// <param name="edits">The values the user gives.</param>
    public void Link(Action<TValue> show, IObservable<TValue> edits)
    {
        ArgumentNullException.ThrowIfNull(show);
        ArgumentNullException.ThrowIfNull(edits);
        _links.Add(Property.Values.SubscribeSafe(value =>
        {
            if (!_writing)
            {
                show(value);
            }
        }));
        _links.Add(edits.SubscribeSafe(value => Write(value, show)));
    }

    /// <summary>Writes an edit, and shows the value kept when it is another one.</summary>
    /// <param name="value">The value the user gave.</param>
    /// <param name="show">Shows a value in the editor.</param>
    private void Write(TValue value, Action<TValue> show)
    {
        _writing = true;
        try
        {
            Property.Write(value);
        }
        finally
        {
            _writing = false;
        }

        var kept = Property.Value;
        if (!EqualityComparer<TValue>.Default.Equals(kept, value))
        {
            show(kept);
        }

        _edited.OnNext(Property);
    }
}
