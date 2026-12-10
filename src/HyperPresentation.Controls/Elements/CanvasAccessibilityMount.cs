// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Diagnostics;
using HyperPresentation.Core.Layout;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Elements;

/// <summary>The identity, viewport and subscription of one accessible canvas subtree.</summary>
[DebuggerDisplay("CanvasAccessibilityMount: {Canvas.Name}")]
internal sealed class CanvasAccessibilityMount
{
    /// <summary>The registry that forwards this mount's events.</summary>
    private readonly CanvasAccessibility _registry;

    /// <summary>The subscription to the app-owned tree.</summary>
    private IDisposable? _subscription;

    /// <summary>Initializes a new instance of the <see cref="CanvasAccessibilityMount"/> class.</summary>
    /// <param name="registry">The window's registry.</param>
    /// <param name="owner">The window's accessibility tree.</param>
    /// <param name="canvas">The owning canvas.</param>
    /// <param name="tree">The app-owned tree.</param>
    internal CanvasAccessibilityMount(CanvasAccessibility registry, ElementAccessibility owner, Canvas canvas, IAccessibleTree tree)
    {
        _registry = registry;
        Owner = owner;
        Canvas = canvas;
        Tree = tree;
        OwnerId = owner.IdOf(canvas);
        Root = tree.RootId;
        Viewport = ElementCanvasScrolling.VisibleBox(canvas);
    }

    /// <summary>Gets the owning canvas.</summary>
    internal Canvas Canvas { get; }

    /// <summary>Gets the window's accessibility tree.</summary>
    internal ElementAccessibility Owner { get; }

    /// <summary>Gets the app-owned tree.</summary>
    internal IAccessibleTree Tree { get; }

    /// <summary>Gets the root's local identifier.</summary>
    internal int Root { get; }

    /// <summary>Gets the canvas's window-wide identifier.</summary>
    internal int OwnerId { get; }

    /// <summary>Gets the window-wide identifiers indexed by local identifier, guarded by the registry.</summary>
    internal Dictionary<int, int> Ids { get; } = [];

    /// <summary>Gets or sets the last viewport in window coordinates, guarded by the registry.</summary>
    internal LayoutRect Viewport { get; set; }

    /// <summary>Starts following the source's changes.</summary>
    internal void Start()
    {
        // A mount starts once, so nothing is stored yet; a stop that runs meanwhile finds nothing, and the check below stops this one.
        Volatile.Write(ref _subscription, Tree.Changes.SubscribeSafe(Forward, LogMessages.SignalFailures(ElementChanges.LoggerOf(Canvas))));
        if (!_registry.IsCurrent(this))
        {
            Stop();
        }
    }

    /// <summary>Stops following changes without disposing the app's tree.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void Stop() => Interlocked.Exchange(ref _subscription, null)?.Dispose();

    /// <summary>Passes a source change to the registry.</summary>
    /// <param name="change">The change in source coordinates.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void Forward(AccessibleChange change) => _registry.Forward(this, change);
}
