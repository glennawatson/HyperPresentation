// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;
using HyperPresentation.Shared;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Controls.Blocks;

/// <summary>
/// What screen readers read of a block list: the list, and each block on the screen as a heading or a list item with its place in
/// the list. It is built only once a reader has asked for the changes, from the blocks in hand each frame.
/// </summary>
[DebuggerDisplay("BlockListTree: {_snapshot.Items.Length} items")]
public sealed class BlockListTree : IAccessibleTree, IDisposable
{
    /// <summary>The list.</summary>
    private readonly BlockListContent _content;

    /// <summary>Reports changes to screen readers.</summary>
    private readonly Signal<AccessibleChange> _changes = new();

    /// <summary>What a reader sees, replaced as a whole each time it changes.</summary>
    private BlockListSnapshot _snapshot = BlockListSnapshot.Empty;

    /// <summary>Whether a reader has asked for the changes.</summary>
    private bool _observed;

    /// <summary>The block last told as having the focus.</summary>
    private int _told = -1;

    /// <summary>Initializes a new instance of the <see cref="BlockListTree"/> class.</summary>
    /// <param name="content">The list.</param>
    public BlockListTree(BlockListContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        _content = content;
    }

    /// <summary>Gets the number of the list.</summary>
    public static int Root { get; } = 1;

    /// <summary>Gets the number of the first block; a block's number is this plus its place in the list.</summary>
    public static int FirstItem { get; } = Root + 1;

    /// <inheritdoc/>
    public int RootId => Root;

    /// <inheritdoc/>
    public int FocusedId => Volatile.Read(ref _snapshot).FocusedId;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes
    {
        get
        {
            Volatile.Write(ref _observed, true);
            return _changes;
        }
    }

    /// <summary>Gets or sets the name screen readers give the list.</summary>
    public string Label { get; set; } = string.Empty;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public AccessibleNode? Get(int id) => Volatile.Read(ref _snapshot).Get(id);

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int HitTest(int x, int y) => Volatile.Read(ref _snapshot).HitTest(x, y);

    /// <inheritdoc/>
    public bool DoAction(int id, int action)
    {
        var index = id - FirstItem;
        if (action != 0 || index < 0 || index >= _content.Store.Count)
        {
            return false;
        }

        BlockListInput.SetCurrent(_content, index);
        BlockListInput.Choose(_content, index);
        return true;
    }

    /// <inheritdoc/>
    public bool Focus(int id)
    {
        var index = id - FirstItem;
        if (index < 0 || index >= _content.Store.Count)
        {
            return false;
        }

        BlockListInput.Move(_content, index);
        return true;
    }

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool SetCaret(int id, int offset) => false;

    /// <inheritdoc/>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _changes.CompleteAndDispose();

    /// <summary>Rebuilds what a reader sees after a frame, when a reader is listening and something it sees changed.</summary>
    /// <param name="view">The part of the canvas the blocks are shown in.</param>
    public void Publish(in LayoutRect view)
    {
        if (!Volatile.Read(ref _observed))
        {
            return;
        }

        var key = new BlockListKey(_content.FirstShown, _content.LastShown, _content.Current, _content.Version, Math.Round(_content.Pane.Scroll.Y), view.Width, view.Height);
        var before = Volatile.Read(ref _snapshot);
        if (before.Key == key)
        {
            return;
        }

        var snapshot = BlockListSnapshot.Build(_content, view, Label, key);
        Volatile.Write(ref _snapshot, snapshot);
        if (_content.Current == _told)
        {
            return;
        }

        if (_content.Current < 0 || snapshot.Get(FirstItem + _content.Current) is not { } current)
        {
            return;
        }

        _told = _content.Current;
        _changes.OnNext(new(AccessibleChangeKind.Focus, current.Id, null, current));
    }
}
