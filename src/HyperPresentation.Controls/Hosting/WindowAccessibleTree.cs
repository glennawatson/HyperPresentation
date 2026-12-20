// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives.Concurrency;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Serves a window's elements to the system's accessibility bridge, which asks from threads of its own. Reading is safe from any
/// thread. What a reader asks an element to do runs on the window thread, where the app's handlers and elements expect it, so from
/// another thread the answer says whether the element takes such a request.
/// </summary>
/// <param name="tree">The elements.</param>
/// <param name="sequencer">The sequencer of the window thread.</param>
[DebuggerDisplay("WindowAccessibleTree: root {RootId}")]
internal sealed class WindowAccessibleTree(IAccessibleTree tree, ContextSequencer sequencer) : IAccessibleTree
{
    /// <inheritdoc/>
    public int RootId => tree.RootId;

    /// <inheritdoc/>
    public int FocusedId => tree.FocusedId;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => tree.Changes;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public AccessibleNode? Get(int id) => tree.Get(id);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int HitTest(int x, int y) => tree.HitTest(x, y);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public AccessibleBounds? CaretBoundsOf(int id) => tree.CaretBoundsOf(id);

    /// <inheritdoc/>
    public bool DoAction(int id, int action) => sequencer.CheckAccess()
        ? tree.DoAction(id, action)
        : tree.Get(id) is { } node && (uint)action < (uint)node.Actions.Length && RunLater(() => _ = tree.DoAction(id, action));

    /// <inheritdoc/>
    public bool Focus(int id) => sequencer.CheckAccess()
        ? tree.Focus(id)
        : tree.Get(id) is { } node && (node.States & AccessibleStates.Focusable) != 0 && RunLater(() => _ = tree.Focus(id));

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset) => sequencer.CheckAccess()
        ? tree.SetCaret(id, offset)
        : tree.Get(id) is { Text: { } text } && (uint)offset <= (uint)text.Value.Length && RunLater(() => _ = tree.SetCaret(id, offset));

    /// <inheritdoc/>
    public bool SetValue(int id, double value) => sequencer.CheckAccess()
        ? tree.SetValue(id, value)
        : tree.Get(id) is { Value.IsRange: true } && RunLater(() => _ = tree.SetValue(id, value));

    /// <summary>Runs work on the window thread.</summary>
    /// <param name="work">The work.</param>
    /// <returns><see langword="true"/>.</returns>
    private bool RunLater(Action work)
    {
        _ = sequencer.Schedule(work);
        return true;
    }
}
