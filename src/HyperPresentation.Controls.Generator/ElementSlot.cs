// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Generator;

/// <summary>The property of another element that holds an element, such as its context menu or a control's header.</summary>
/// <param name="Owner">The place of the element that has the property, or -1 for an element no property holds.</param>
/// <param name="Member">The property's name.</param>
/// <param name="Adds">Whether the property is a panel or collection the element is added to, rather than set to it.</param>
internal readonly record struct ElementSlot(int Owner, string Member, bool Adds)
{
    /// <summary>The property that holds an element's context menu.</summary>
    private const string ContextMenu = nameof(ContextMenu);

    /// <summary>Gets the slot of an element no property holds.</summary>
    internal static ElementSlot None { get; } = new(-1, string.Empty, false);

    /// <summary>Gets the slot of an element's context menu.</summary>
    /// <param name="owner">The place of the element.</param>
    /// <returns>The slot.</returns>
    internal static ElementSlot MenuOf(int owner) => new(owner, ContextMenu, false);

    /// <summary>Writes what follows the owner to put an element in the slot.</summary>
    /// <param name="variable">The element.</param>
    /// <returns>The C#.</returns>
    internal string Put(string variable) => Adds ? $".{Member}.Add({variable})" : $".{Member} = {variable}";
}
