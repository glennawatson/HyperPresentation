// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Controls.PropertyEditing;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Lists the properties of an object under their category headings with an editor beside each name, as a settings sheet does. Give it
/// the object as its <see cref="Target"/>: the build writes how to read and write the object's properties, taking their names, headings
/// and limits from the ComponentModel and DataAnnotations attributes on them. Edits are written to the object, and an object that
/// reports its changes is followed. Add editors of your own with <see cref="Editors"/>.
/// </summary>
[DebuggerDisplay("PropertyGrid {Name}: {Properties.Count} properties")]
public sealed partial class PropertyGrid : IGenerated, IComposedControl
{
    /// <summary>Signals each edit the user makes.</summary>
    private readonly Signal<PropertyItem> _edited = new();

    /// <summary>What keeps the editors and the properties in step, ended when the editors are made again.</summary>
    private MultipleDisposable _links = new();

    /// <summary>
    /// Gets or sets the object whose properties are shown, or <see langword="null"/> for none. Setting it sets <see cref="Properties"/>.
    /// Register the properties of a type the build did not see with <see cref="PropertySources"/>.
    /// </summary>
    public object? Target
    {
        get;
        set
        {
            if (ReferenceEquals(field, value))
            {
                return;
            }

            field = value;
            var properties = value is null ? [] : PropertySources.Of(value);
            if (properties is null)
            {
                var problem = $"The properties of {value!.GetType()} are not known, so the property grid is empty. Register them with {nameof(PropertySources)}.";
                LogMessages.CarriedOn(ElementChanges.LoggerOf(this), null, problem);
            }

            Properties = properties ?? [];
            ElementState.RaisePropertyChanged(this, nameof(Target));
        }
    }

    /// <summary>Gets or sets the properties shown; setting a new list makes the editors again. <see cref="Target"/> sets it from an object.</summary>
    public IReadOnlyList<PropertyItem> Properties
    {
        get;
        set
        {
            var properties = value ?? [];
            if (ReferenceEquals(field, properties))
            {
                return;
            }

            field = properties;
            Build();
            ElementState.RaisePropertyChanged(this, nameof(Properties));
        }
    } = [];

    /// <summary>Gets or sets the app's own editors, which come before those the grid comes with. Add them to the set before giving it to the grid.</summary>
    public PropertyEditorSet Editors
    {
        get;
        set
        {
            var editors = value ?? new();
            if (ReferenceEquals(field, editors))
            {
                return;
            }

            field = editors;
            Build();
            ElementState.RaisePropertyChanged(this, nameof(Editors));
        }
    } = new();

    /// <summary>Gets each property the user edits, once its new value is written.</summary>
    public IObservable<PropertyItem> Edited => _edited;

    /// <summary>Makes the editors again for the properties shown now.</summary>
    private void Build()
    {
        _links.Dispose();
        _links = new();
        PropertyRows.Build(this, _edited, _links);
    }

    /// <summary>Lets go of the properties and completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        _links.Dispose();
        _edited.CompleteAndDispose();
    }
}
