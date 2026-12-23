// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>An accessible tree a test builds and changes by hand, which notes what a bridge asks of it.</summary>
internal sealed class ScriptedTree : IAccessibleTree, IDisposable
{
    /// <summary>The elements by number.</summary>
    private readonly Dictionary<int, AccessibleNode> _nodes = [];

    /// <summary>The changes a test publishes.</summary>
    private readonly Signal<AccessibleChange> _changes = new();

    /// <inheritdoc/>
    public int RootId => 1;

    /// <inheritdoc/>
    public int FocusedId { get; set; } = -1;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => _changes;

    /// <summary>Gets what the bridge asked of the tree, each as its name and arguments.</summary>
    public List<string> Asked { get; } = [];

    /// <inheritdoc/>
    public AccessibleNode? Get(int id) => _nodes.GetValueOrDefault(id);

    /// <inheritdoc/>
    public int HitTest(int x, int y) => -1;

    /// <inheritdoc/>
    public bool DoAction(int id, int action)
    {
        Asked.Add($"action {id} {action}");
        return true;
    }

    /// <inheritdoc/>
    public bool Focus(int id)
    {
        Asked.Add($"focus {id}");
        return true;
    }

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset) => false;

    /// <inheritdoc/>
    public void Dispose() => _changes.Dispose();

    /// <summary>Makes an element with the states of one that is enabled and showing.</summary>
    /// <param name="id">The element's number.</param>
    /// <param name="role">The kind of element.</param>
    /// <param name="name">The element's name.</param>
    /// <param name="children">The numbers of the elements inside it.</param>
    /// <returns>The element.</returns>
    internal static AccessibleNode Node(int id, AccessibleRole role, string name, params int[] children) =>
        new(id, -1, role, name, string.Empty, AccessibleStates.Enabled | AccessibleStates.Showing, default, children, 0, 0, 0, string.Empty, [], null, 0);

    /// <summary>Puts an element in the tree, in place of any with its number, without telling of it.</summary>
    /// <param name="node">The element.</param>
    internal void Put(AccessibleNode node) => _nodes[node.Id] = node;

    /// <summary>Takes an element out of the tree without telling of it.</summary>
    /// <param name="id">The element's number.</param>
    internal void Drop(int id) => _ = _nodes.Remove(id);

    /// <summary>Tells of a change.</summary>
    /// <param name="kind">What changed.</param>
    /// <param name="id">The number of the element that changed.</param>
    internal void Tell(AccessibleChangeKind kind, int id) => _changes.OnNext(new(kind, id, null, Get(id)));

    /// <summary>Tells of words to speak.</summary>
    /// <param name="message">The words, or <see langword="null"/> for a change with none.</param>
    internal void Announce(string? message) => _changes.OnNext(new(AccessibleChangeKind.Announcement, RootId, null, null) { Message = message });
}
