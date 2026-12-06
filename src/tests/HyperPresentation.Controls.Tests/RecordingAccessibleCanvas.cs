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

    /// <summary>The stream exposed to the host.</summary>
    private readonly ChangeStream _changes = new();

    /// <inheritdoc/>
    public int RootId => 1;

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

    /// <inheritdoc/>
    public AccessibleNode? Get(int id) => id switch
    {
        1 => new(RootId, -1, AccessibleRole.Document, "Reading", string.Empty, AccessibleStates.Showing, TextBounds, [TextId], 0, 0, 0, string.Empty, [], null, 0),
        TextId => new(
            TextId,
            RootId,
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
    internal void Raise(AccessibleChangeKind kind) => _changes.Observer?.OnNext(new(kind, TextId, null, Get(TextId)));

    /// <summary>A tracked subscription that stops listening on disposal.</summary>
    private sealed class ChangeStream : IObservable<AccessibleChange>, IDisposable
    {
        /// <summary>Gets the current subscriber.</summary>
        internal IObserver<AccessibleChange>? Observer { get; private set; }

        /// <inheritdoc/>
        public IDisposable Subscribe(IObserver<AccessibleChange> observer)
        {
            Observer = observer;
            return this;
        }

        /// <inheritdoc/>
        public void Dispose() => Observer = null;
    }
}
