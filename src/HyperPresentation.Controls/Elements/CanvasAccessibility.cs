// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Runtime.CompilerServices;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Core.Layout;

namespace HyperPresentation.Controls.Elements;

/// <summary>Maps app-owned canvas accessibility trees into one window's identifier and coordinate space.</summary>
[DebuggerDisplay("CanvasAccessibility: {_mounts.Count} mounts")]
internal sealed class CanvasAccessibility : IDisposable
{
    /// <summary>Protects mount and identifier tables shared with platform readers.</summary>
    private readonly Lock _gate = new();

    /// <summary>The live mounts by canvas.</summary>
    private readonly Dictionary<Canvas, CanvasAccessibilityMount> _mounts = [];

    /// <summary>The source address for each window-wide identifier.</summary>
    private readonly Dictionary<int, CanvasAccessibleId> _addresses = [];

    /// <summary>Whether the window tree has stopped accepting mounts.</summary>
    private bool _disposed;

    /// <inheritdoc/>
    public void Dispose()
    {
        CanvasAccessibilityMount[] mounts;
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            mounts = [.. _mounts.Values];
            _mounts.Clear();
            _addresses.Clear();
        }

        foreach (var mount in mounts)
        {
            mount.Stop();
        }
    }

    /// <summary>Replaces a canvas's mount without taking ownership of its source.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="tree">The new source, or null.</param>
    /// <param name="announce">Whether to announce the change to bridges already listening.</param>
    /// <param name="owner">The window tree.</param>
    internal void Set(Canvas canvas, IAccessibleTree? tree, bool announce, ElementAccessibility owner)
    {
        var old = Find(canvas);
        if (old is not null && ReferenceEquals(old.Tree, tree))
        {
            return;
        }

        if (old is not null)
        {
            Detach(old, announce);
        }

        if (tree is not null)
        {
            Attach(canvas, tree, announce, owner);
        }
    }

    /// <summary>Updates canvas geometry after layout without consulting any app-owned trees.</summary>
    internal void UpdateViewports()
    {
        lock (_gate)
        {
            foreach (var mount in _mounts.Values)
            {
                mount.Viewport = ElementCanvasScrolling.VisibleBox(mount.Canvas);
            }
        }
    }

    /// <summary>Updates just one mounted viewport when the canvas's internal scroll bars change.</summary>
    /// <param name="canvas">The canvas.</param>
    internal void UpdateViewport(Canvas canvas)
    {
        lock (_gate)
        {
            if (!_mounts.TryGetValue(canvas, out var mount))
            {
                return;
            }

            mount.Viewport = ElementCanvasScrolling.VisibleBox(canvas);
        }
    }

    /// <summary>Returns the mounted root as the canvas's child.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <returns>The child's identifier, or -1 without a mount.</returns>
    internal int RootOf(Canvas canvas) => Find(canvas) is { } mount ? Map(mount, mount.Root) : -1;

    /// <summary>Reads focus within a canvas.</summary>
    /// <param name="canvas">The focused canvas.</param>
    /// <returns>The mounted focused identifier, or -1 for focus on the canvas itself.</returns>
    internal int FocusOf(Canvas canvas) => Find(canvas) is { } mount ? Map(mount, mount.Tree.FocusedId) : -1;

    /// <summary>Delegates a hit in the canvas viewport to its mounted tree.</summary>
    /// <param name="canvas">The canvas hit by the host.</param>
    /// <param name="x">The window x coordinate.</param>
    /// <param name="y">The window y coordinate.</param>
    /// <returns>The window-wide identifier, or -1 when the source did not take the hit.</returns>
    internal int Hit(Canvas canvas, int x, int y)
    {
        var mount = Find(canvas);
        if (mount is null)
        {
            return -1;
        }

        var viewport = ViewportOf(mount);
        if (!viewport.Contains(x, y))
        {
            return -1;
        }

        var id = mount.Tree.HitTest(x - (int)Math.Round(viewport.X), y - (int)Math.Round(viewport.Y));
        return Map(mount, id);
    }

    /// <summary>Finds the app-owned address behind a window-wide identifier.</summary>
    /// <param name="id">The window-wide identifier.</param>
    /// <param name="address">Receives the source address.</param>
    /// <returns>Whether the address still belongs to a live mount.</returns>
    internal bool TryAddress(int id, out CanvasAccessibleId address)
    {
        lock (_gate)
        {
            return _addresses.TryGetValue(id, out address);
        }
    }

    /// <summary>Gets a source node with its identifiers and bounds translated into the window tree.</summary>
    /// <param name="address">The source address.</param>
    /// <returns>The translated node, or null when removed.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal AccessibleNode? Get(in CanvasAccessibleId address) => Translate(address.Mount, address.Mount.Tree.Get(address.Id));

    /// <summary>Gets whether this mount is still attached to the window.</summary>
    /// <param name="mount">The mount.</param>
    /// <returns>Whether the mount is current.</returns>
    internal bool IsCurrent(CanvasAccessibilityMount mount)
    {
        lock (_gate)
        {
            return Current(mount);
        }
    }

    /// <summary>Forwards a source change with window-wide identifiers.</summary>
    /// <param name="mount">The source mount.</param>
    /// <param name="change">The source change.</param>
    internal void Forward(CanvasAccessibilityMount mount, AccessibleChange change)
    {
        var id = Map(mount, change.NodeId >= 0 ? change.NodeId : mount.Root);
        if (id < 0)
        {
            return;
        }

        var previous = Translate(mount, change.Previous);
        var current = Translate(mount, change.Current);
        if (IsCurrent(mount))
        {
            mount.Owner.PublishCanvasChange(mount.Canvas, change with { NodeId = id, Previous = previous, Current = current });
        }
    }

    /// <summary>Moves local pixels into the window and clips them to the canvas viewport.</summary>
    /// <param name="viewport">The canvas viewport.</param>
    /// <param name="local">The local bounds.</param>
    /// <returns>The visible bounds in window coordinates.</returns>
    private static AccessibleBounds TranslateBounds(in LayoutRect viewport, in AccessibleBounds local)
    {
        var translated = new LayoutRect(viewport.X + local.X, viewport.Y + local.Y, local.Width, local.Height);
        var clipped = viewport.Intersect(translated);
        return new((int)Math.Round(clipped.X), (int)Math.Round(clipped.Y), (int)Math.Round(clipped.Width), (int)Math.Round(clipped.Height));
    }

    /// <summary>Registers a source and starts its subscription after publishing the new root.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <param name="tree">The source tree.</param>
    /// <param name="announce">Whether to report addition.</param>
    /// <param name="owner">The window tree.</param>
    private void Attach(Canvas canvas, IAccessibleTree tree, bool announce, ElementAccessibility owner)
    {
        var mount = new CanvasAccessibilityMount(this, owner, canvas, tree);
        lock (_gate)
        {
            if (_disposed || !ReferenceEquals(canvas.AccessibleContent, tree) || !_mounts.TryAdd(canvas, mount))
            {
                return;
            }
        }

        if (announce && Translate(mount, tree.Get(mount.Root)) is { } root)
        {
            owner.PublishCanvasChange(canvas, new(AccessibleChangeKind.Added, root.Id, null, root));
        }

        if (IsCurrent(mount))
        {
            mount.Start();
        }
    }

    /// <summary>Removes an entire mount and its identifiers before notifying observers.</summary>
    /// <param name="mount">The mount to remove.</param>
    /// <param name="announce">Whether to report removal.</param>
    private void Detach(CanvasAccessibilityMount mount, bool announce)
    {
        var root = announce ? Translate(mount, mount.Tree.Get(mount.Root)) : null;
        lock (_gate)
        {
            if (!Current(mount))
            {
                return;
            }

            _ = _mounts.Remove(mount.Canvas);
            foreach (var id in mount.Ids.Values)
            {
                _ = _addresses.Remove(id);
            }
        }

        mount.Stop();
        if (root is not null)
        {
            mount.Owner.PublishCanvasChange(mount.Canvas, new(AccessibleChangeKind.Removed, root.Id, root, null));
        }
    }

    /// <summary>Gets the current mount for a canvas.</summary>
    /// <param name="canvas">The canvas.</param>
    /// <returns>The mount or null.</returns>
    private CanvasAccessibilityMount? Find(Canvas canvas)
    {
        lock (_gate)
        {
            return _mounts.GetValueOrDefault(canvas);
        }
    }

    /// <summary>Gets the saved viewport for a mount.</summary>
    /// <param name="mount">The mount.</param>
    /// <returns>The viewport.</returns>
    private LayoutRect ViewportOf(CanvasAccessibilityMount mount)
    {
        lock (_gate)
        {
            return mount.Viewport;
        }
    }

    /// <summary>Checks a mount under the registry lock.</summary>
    /// <param name="mount">The mount.</param>
    /// <returns>Whether it is still current.</returns>
    private bool Current(CanvasAccessibilityMount mount) => _mounts.TryGetValue(mount.Canvas, out var current) && current == mount;

    /// <summary>Gets a window-wide identifier if the local identifier and mount are valid.</summary>
    /// <param name="mount">The mount.</param>
    /// <param name="id">The local identifier.</param>
    /// <returns>The identifier, or -1 when unavailable.</returns>
    private int Map(CanvasAccessibilityMount mount, int id)
    {
        lock (_gate)
        {
            return id >= 0 && Current(mount) ? MapCurrent(mount, id) : -1;
        }
    }

    /// <summary>Gets or creates an identifier for a live mount under the registry lock.</summary>
    /// <param name="mount">The mount.</param>
    /// <param name="id">The local identifier.</param>
    /// <returns>The window-wide identifier.</returns>
    private int MapCurrent(CanvasAccessibilityMount mount, int id)
    {
        if (mount.Ids.TryGetValue(id, out var windowId))
        {
            return windowId;
        }

        windowId = mount.Owner.NextId();
        mount.Ids.Add(id, windowId);
        _addresses.Add(windowId, new(mount, id));
        return windowId;
    }

    /// <summary>Maps a snapshot without changing the source or calling it under the registry lock.</summary>
    /// <param name="mount">The mount.</param>
    /// <param name="node">The source snapshot.</param>
    /// <returns>The mapped snapshot or null if it is no longer attached.</returns>
    private AccessibleNode? Translate(CanvasAccessibilityMount mount, AccessibleNode? node)
    {
        lock (_gate)
        {
            if (node is null || !Current(mount))
            {
                return null;
            }

            var children = node.Children.Length > 0 ? new int[node.Children.Length] : [];
            for (var i = 0; i < children.Length; i++)
            {
                children[i] = MapCurrent(mount, node.Children[i]);
            }

            var parent = node.Id == mount.Root || node.ParentId < 0 ? mount.OwnerId : MapCurrent(mount, node.ParentId);
            var bounds = TranslateBounds(mount.Viewport, node.Bounds);
            return node with
            {
                Id = MapCurrent(mount, node.Id),
                ParentId = parent,
                Children = children,
                Bounds = bounds,
                States = bounds.Width == 0 || bounds.Height == 0 ? node.States & ~AccessibleStates.Showing : node.States,
                WindowNumber = 0,
            };
        }
    }
}
