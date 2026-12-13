// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// Lists properties under their category headings with an editor beside each name, as a settings sheet or a property grid does: a text
/// field, a number box, a switch or a combo box by the property's <see cref="PropertyKind"/>. Its children are made from
/// <see cref="Properties"/>; each editor keeps its own keyboard and is read with the property's name. Edits come out as
/// <see cref="Edited"/>; the grid does not change <see cref="Properties"/> itself.
/// </summary>
[GeneratedElement(ElementShape.Children, Orientation.Vertical)]
[DebuggerDisplay("PropertyGrid {Name}: {Properties.Count} properties")]
public sealed partial class PropertyGrid : IPanel
{
    /// <summary>Signals each edit the user makes.</summary>
    private readonly Signal<PropertyEdit> _edited = new();

    /// <summary>Gets or sets the properties shown; setting a new list makes the editors again.</summary>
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
            PropertyEditors.Build(this);
        }
    } = [];

    /// <summary>Gets the edits the user makes, with the property's name and new value.</summary>
    public IObservable<PropertyEdit> Edited => _edited;

    /// <summary>Gets the watches on the editors' changes, ended when the editors are made again.</summary>
    internal List<IDisposable> EditorWatches { get; } = [];

    /// <summary>Signals an edit the user made in one of the editors.</summary>
    /// <param name="edit">The edit.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Report(PropertyEdit edit) => _edited.OnNext(edit);

    /// <summary>Ends the watches on the editors and completes the element's change signals once it is disposed.</summary>
    private void Release()
    {
        PropertyEditors.EndWatches(this);
        _edited.OnCompleted();
        _edited.Dispose();
    }
}
