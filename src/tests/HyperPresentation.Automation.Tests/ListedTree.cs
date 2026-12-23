// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives.Advanced;

namespace HyperPresentation.Automation.Tests;

/// <summary>A tree a test lists element by element, which may be as badly formed as the test likes.</summary>
internal sealed class ListedTree : IAccessibleTree
{
    /// <summary>The side of every element's box.</summary>
    internal const int Side = 20;

    /// <inheritdoc/>
    public int RootId { get; set; }

    /// <inheritdoc/>
    public int FocusedId => -1;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => ImmutableNeverSignal<AccessibleChange>.Instance;

    /// <summary>Gets the elements by number.</summary>
    internal Dictionary<int, AccessibleNode> Nodes { get; } = [];

    /// <summary>Gets or sets the number of the element every point hits.</summary>
    internal int Hit { get; set; } = -1;

    /// <summary>Gets or sets a value indicating whether an element takes the keyboard when asked.</summary>
    internal bool TakesFocus { get; set; }

    /// <inheritdoc/>
    public AccessibleNode? Get(int id) => Nodes.GetValueOrDefault(id);

    /// <inheritdoc/>
    public int HitTest(int x, int y) => Hit;

    /// <inheritdoc/>
    public bool DoAction(int id, int action) => false;

    /// <inheritdoc/>
    public bool Focus(int id) => TakesFocus;

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset) => false;

    /// <summary>Makes an element with a box at the top left.</summary>
    /// <param name="id">The element's number.</param>
    /// <param name="parent">The parent's number.</param>
    /// <param name="role">The role.</param>
    /// <param name="name">The name.</param>
    /// <param name="children">The numbers of the children.</param>
    /// <returns>The element.</returns>
    internal static AccessibleNode Node(int id, int parent, AccessibleRole role, string name, params int[] children) => new(
        id,
        parent,
        role,
        name,
        string.Empty,
        AccessibleStates.Enabled | AccessibleStates.Showing,
        new(0, 0, Side, Side),
        children,
        0,
        0,
        0,
        string.Empty,
        [],
        null,
        0);

    /// <summary>Adds an element.</summary>
    /// <param name="id">The element's number.</param>
    /// <param name="parent">The parent's number.</param>
    /// <param name="role">The role.</param>
    /// <param name="name">The name.</param>
    /// <param name="children">The numbers of the children.</param>
    /// <returns>This tree.</returns>
    internal ListedTree Add(int id, int parent, AccessibleRole role, string name, params int[] children)
    {
        Nodes[id] = Node(id, parent, role, name, children);
        return this;
    }
}
