// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>One property a <see cref="PropertyGrid"/> shows, read and written as its own type.</summary>
/// <typeparam name="TValue">The type of the property's value.</typeparam>
[DebuggerDisplay("PropertyItem: {Name} = {Value}")]
public sealed class PropertyItem<TValue> : IPropertyItem
{
    /// <summary>Reads the value.</summary>
    private readonly Func<TValue> _read;

    /// <summary>Writes the value, or <see langword="null"/> for a property the user cannot change.</summary>
    private readonly Action<TValue>? _write;

    /// <summary>Initializes a new instance of the <see cref="PropertyItem{TValue}"/> class.</summary>
    /// <param name="name">The property's name in code.</param>
    /// <param name="read">Reads the value.</param>
    /// <param name="write">Writes the value the user gives, or <see langword="null"/> for a property they cannot change.</param>
    /// <param name="editor">Makes the editor, such as one of <see cref="PropertyEditors"/>.</param>
    public PropertyItem([StringLength(int.MaxValue, MinimumLength = 1)] string name, Func<TValue> read, Action<TValue>? write, IPropertyEditor<TValue> editor)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(editor);
        Name = name;
        DisplayName = name;
        _read = read;
        _write = write;
        Editor = editor;
        Values = new CurrentValueSignal<TValue>(read, static _ => EmptyDisposable.Instance);
    }

    /// <inheritdoc/>
    public string Name { get; }

    /// <inheritdoc/>
    public string DisplayName { get; init; }

    /// <inheritdoc/>
    public string Category { get; init; } = string.Empty;

    /// <inheritdoc/>
    public string Description { get; init; } = string.Empty;

    /// <inheritdoc/>
    public double Minimum { get; init; } = double.NegativeInfinity;

    /// <inheritdoc/>
    public double Maximum { get; init; } = double.PositiveInfinity;

    /// <inheritdoc/>
    public int MaxLength { get; init; }

    /// <inheritdoc/>
    public bool IsReadOnly => _write is null;

    /// <summary>Gets the value the property has now.</summary>
    public TValue Value => _read();

    /// <summary>Gets the property's values: the one it has now, then each new one its object reports.</summary>
    public IObservable<TValue> Values { get; init; }

    /// <summary>Gets what makes the property's editor when the grid has none of the app's own for it.</summary>
    public IPropertyEditor<TValue> Editor { get; }

    /// <summary>Writes a value the user gave. A property they cannot change keeps its own.</summary>
    /// <param name="value">The value.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Write(TValue value) => _write?.Invoke(value);

    /// <inheritdoc/>
    public IElement CreateEditor(PropertyEditorSet editors, IObserver<IPropertyItem> edited, MultipleDisposable links)
    {
        ArgumentNullException.ThrowIfNull(editors);
        return (editors.Find(this) ?? Editor).Create(new(this, edited, links));
    }
}
