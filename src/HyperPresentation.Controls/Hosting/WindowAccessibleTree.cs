// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Hosting;

/// <summary>
/// Serves a window's elements to the system's accessibility bridge, which asks from threads of its own. Reading is safe from any
/// thread. What a reader asks an element to do runs on the window thread, where the app's handlers and elements expect it, so from
/// another thread the answer says whether the element takes such a request.
/// </summary>
/// <param name="tree">The elements.</param>
/// <param name="context">The context of the window thread.</param>
[DebuggerDisplay("WindowAccessibleTree: root {RootId}")]
internal sealed class WindowAccessibleTree(IAccessibleTree tree, WindowSynchronizationContext context) : IAccessibleTree
{
    /// <inheritdoc/>
    public int RootId => tree.RootId;

    /// <inheritdoc/>
    public int FocusedId => tree.FocusedId;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => tree.Changes;

    /// <summary>Gets a value indicating whether the caller is on the window thread.</summary>
    private bool IsOnWindowThread => Environment.CurrentManagedThreadId == context.Thread;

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
    public bool DoAction(int id, int action) => IsOnWindowThread
        ? tree.DoAction(id, action)
        : tree.Get(id) is { } node && (uint)action < (uint)node.Actions.Length && Post(() => _ = tree.DoAction(id, action));

    /// <inheritdoc/>
    public bool Focus(int id) => IsOnWindowThread
        ? tree.Focus(id)
        : tree.Get(id) is { } node && (node.States & AccessibleStates.Focusable) != 0 && Post(() => _ = tree.Focus(id));

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset) => IsOnWindowThread
        ? tree.SetCaret(id, offset)
        : tree.Get(id) is { Text: { } text } && (uint)offset <= (uint)text.Value.Length && Post(() => _ = tree.SetCaret(id, offset));

    /// <inheritdoc/>
    public bool SetValue(int id, double value) => IsOnWindowThread
        ? tree.SetValue(id, value)
        : tree.Get(id) is { Value.IsRange: true } && Post(() => _ = tree.SetValue(id, value));

    /// <summary>Runs work on the window thread.</summary>
    /// <param name="work">The work.</param>
    /// <returns><see langword="true"/>.</returns>
    private bool Post(Action work)
    {
        context.Post(static state => ((Action)state!)(), work);
        return true;
    }
}
