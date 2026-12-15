// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Tests.Fuzzing;

/// <summary>A canvas's own tree of generated parts, which the app changes at any time.</summary>
/// <param name="parents">Each part's parent, where part 0 is the root.</param>
internal sealed class FuzzCanvasTree(int[] parents) : IAccessibleTree
{
    /// <summary>The side of a part.</summary>
    private const int Side = 40;

    /// <summary>The changes.</summary>
    private readonly Signal<AccessibleChange> _changes = new();

    /// <inheritdoc/>
    public int RootId => 0;

    /// <inheritdoc/>
    public int FocusedId { get; private set; } = -1;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes
    {
        get
        {
            Meddle?.Invoke();
            return _changes;
        }
    }

    /// <summary>Gets or sets what the app does while the window is asking the tree for something.</summary>
    internal Action? Meddle { get; set; }

    /// <inheritdoc/>
    public AccessibleNode? Get(int id)
    {
        Meddle?.Invoke();
        if ((uint)id > (uint)parents.Length)
        {
            return null;
        }

        var parent = id == 0 ? -1 : parents[id - 1] % id;
        var children = Enumerable.Range(id + 1, parents.Length - id).Where(child => parents[child - 1] % child == id).ToArray();
        return new(
            id,
            parent,
            id == 0 ? AccessibleRole.Document : AccessibleRole.Edit,
            "Part",
            string.Empty,
            AccessibleStates.Showing,
            new(id, id, Side, Side),
            children,
            0,
            0,
            0,
            string.Empty,
            id == 0 ? [] : ["edit"],
            null,
            0);
    }

    /// <inheritdoc/>
    public int HitTest(int x, int y) => ((x + y) % (parents.Length + (1 + 1))) - 1;

    /// <inheritdoc/>
    public bool DoAction(int id, int action) => action == 0;

    /// <inheritdoc/>
    public bool Focus(int id)
    {
        FocusedId = id;
        Raise(AccessibleChangeKind.Focus, id);
        return true;
    }

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset)
    {
        Raise(AccessibleChangeKind.Caret, id);
        return offset >= 0;
    }

    /// <summary>Tells the window of a change.</summary>
    /// <param name="kind">What changed.</param>
    /// <param name="id">The part.</param>
    internal void Raise(AccessibleChangeKind kind, int id) => _changes.OnNext(new(kind, id, null, Get(id)));
}
