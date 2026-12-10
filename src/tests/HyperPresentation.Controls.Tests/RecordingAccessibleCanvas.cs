// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Tests;

/// <summary>A private two-node document that records calls made by a window's accessibility tree.</summary>
[DebuggerDisplay("RecordingAccessibleCanvas: {FocusedId}")]
internal sealed class RecordingAccessibleCanvas : IAccessibleTree
{
    /// <summary>A node id reused deliberately by every test document.</summary>
    internal const int TextId = 2;

    /// <summary>The bounds of the text node, local to the canvas.</summary>
    internal static readonly AccessibleBounds TextBounds = new(1, 1, 20, 10);

    /// <summary>The root node's id.</summary>
    private const int Root = 1;

    /// <summary>The stream exposed to the host.</summary>
    private readonly ChangeStream _changes = new();

    /// <inheritdoc/>
    public int RootId
    {
        get
        {
            // App code runs here, so a test can change the window's trees while a mount is being made.
            var hook = WhenRootRead;
            WhenRootRead = null;
            hook?.Invoke();
            return Root;
        }
    }

    /// <inheritdoc/>
    public int FocusedId { get; private set; } = -1;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes => _changes;

    /// <summary>Gets whether the window still subscribes to the document.</summary>
    internal bool HasSubscriber => _changes.Observer is not null;

    /// <summary>Gets the forwarded action index.</summary>
    internal int Action { get; private set; } = -1;

    /// <summary>Gets the last forwarded caret offset.</summary>
    internal int Caret { get; private set; } = -1;

    /// <summary>Gets or sets what runs once the next time the root is read.</summary>
    internal Action? WhenRootRead { get; set; }

    /// <summary>Gets or sets what runs once the window subscribes to the changes.</summary>
    internal Action? WhenSubscribed
    {
        get => _changes.WhenSubscribed;
        set => _changes.WhenSubscribed = value;
    }

    /// <summary>Gets or sets what runs once the next time a node is focused.</summary>
    internal Action? WhenFocused { get; set; }

    /// <summary>Gets or sets what runs once the next time a node is read.</summary>
    internal Action? WhenRead { get; set; }

    /// <inheritdoc/>
    public AccessibleNode? Get(int id)
    {
        // App code runs here, so a test can change the window's trees while the window reads a node.
        var hook = WhenRead;
        WhenRead = null;
        hook?.Invoke();
        return Node(id);
    }

    /// <inheritdoc/>
    public int HitTest(int x, int y) => x == TextBounds.X && y == TextBounds.Y ? TextId : -1;

    /// <inheritdoc/>
    public bool DoAction(int id, int action)
    {
        Action = action;
        return id == TextId;
    }

    /// <inheritdoc/>
    public bool Focus(int id)
    {
        var hook = WhenFocused;
        WhenFocused = null;
        hook?.Invoke();
        FocusedId = id;
        Raise(AccessibleChangeKind.Focus);
        return id == TextId;
    }

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset)
    {
        Caret = offset;
        Raise(AccessibleChangeKind.Caret);
        return id == TextId;
    }

    /// <summary>Reports one change on the text node with local identifiers.</summary>
    /// <param name="kind">The change kind.</param>
    internal void Raise(AccessibleChangeKind kind) => Raise(kind, TextId);

    /// <summary>Reports one change on a node, or on the whole document for a negative identifier.</summary>
    /// <param name="kind">The change kind.</param>
    /// <param name="id">The local identifier, or negative for the root.</param>
    internal void Raise(AccessibleChangeKind kind, int id) => _changes.Observer?.OnNext(new(kind, id, null, Node(id)));

    /// <summary>Gets a node of the document.</summary>
    /// <param name="id">The local identifier.</param>
    /// <returns>The node, or null for an unknown identifier.</returns>
    private AccessibleNode? Node(int id) => id switch
    {
        Root => new(Root, -1, AccessibleRole.Document, "Reading", string.Empty, AccessibleStates.Showing, TextBounds, [TextId], 0, 0, 0, string.Empty, [], null, 0),
        TextId => new(
            TextId,
            Root,
            AccessibleRole.Edit,
            "A paragraph",
            string.Empty,
            AccessibleStates.Showing,
            TextBounds,
            [],
            0,
            0,
            0,
            string.Empty,
            ["read", "edit"],
            new("A paragraph", Caret, 0, 1),
            0),
        _ => null,
    };

    /// <summary>A tracked subscription that stops listening on disposal.</summary>
    private sealed class ChangeStream : IObservable<AccessibleChange>, IDisposable
    {
        /// <summary>Gets the current subscriber.</summary>
        internal IObserver<AccessibleChange>? Observer { get; private set; }

        /// <summary>Gets or sets what runs once after the next subscription.</summary>
        internal Action? WhenSubscribed { get; set; }

        /// <inheritdoc/>
        public IDisposable Subscribe(IObserver<AccessibleChange> observer)
        {
            Observer = observer;
            var hook = WhenSubscribed;
            WhenSubscribed = null;
            hook?.Invoke();
            return this;
        }

        /// <inheritdoc/>
        public void Dispose() => Observer = null;
    }
}
