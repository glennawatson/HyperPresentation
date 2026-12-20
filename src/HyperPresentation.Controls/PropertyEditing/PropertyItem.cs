// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;
using ReactiveUI.Primitives.Disposables;

namespace HyperPresentation.Controls.PropertyEditing;

/// <summary>
/// One property a <see cref="PropertyGrid"/> shows: its name, how it is described, and what it may hold. The build makes these for the
/// objects a grid is given; make a <see cref="PropertyItem{TValue}"/> for a property that belongs to no object.
/// </summary>
[DebuggerDisplay("PropertyItem: {Name}")]
public abstract class PropertyItem
{
    /// <summary>Initializes a new instance of the <see cref="PropertyItem"/> class.</summary>
    /// <param name="name">The property's name in code, which editors for one property are found by.</param>
    protected PropertyItem([StringLength(int.MaxValue, MinimumLength = 1)] string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        Name = name;
        DisplayName = name;
    }

    /// <summary>Gets the property's name in code.</summary>
    public string Name { get; }

    /// <summary>Gets the name shown beside the editor and spoken as the editor's name.</summary>
    public string DisplayName { get; init; }

    /// <summary>Gets the heading the property is listed under; empty for none.</summary>
    public string Category { get; init; } = string.Empty;

    /// <summary>Gets what the property is for, shown as a tip and spoken after its name; empty for none.</summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>Gets the least number the property takes.</summary>
    public double Minimum { get; init; } = double.NegativeInfinity;

    /// <summary>Gets the greatest number the property takes.</summary>
    public double Maximum { get; init; } = double.PositiveInfinity;

    /// <summary>Gets the most characters the property's text takes; 0 for no limit.</summary>
    public int MaxLength { get; init; }

    /// <summary>Gets a value indicating whether the user can see but not change the property.</summary>
    public abstract bool IsReadOnly { get; }

    /// <summary>Makes the property's editor.</summary>
    /// <param name="editors">The editors the app added, which come before the property's own.</param>
    /// <param name="edited">Told of the property after each edit.</param>
    /// <param name="links">Takes what keeps the editor and the property in step, which the caller ends with the editor.</param>
    /// <returns>The editor.</returns>
    public abstract IElement CreateEditor(PropertyEditorSet editors, IObserver<PropertyItem> edited, MultipleDisposable links);
}
