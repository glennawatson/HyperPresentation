// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Windowing.Tests;

/// <summary>An accessible tree in which one element names a parent that does not list it, so its siblings cannot be found.</summary>
internal sealed class UnlistedChildTree : IAccessibleTree
{
    /// <summary>The root.</summary>
    internal const int RootNumber = 1;

    /// <summary>A child the root lists.</summary>
    internal const int Listed = 2;

    /// <summary>A child that names the root as its parent without being listed by it.</summary>
    internal const int Unlisted = 3;

    /// <summary>The nodes by number.</summary>
    private readonly Dictionary<int, AccessibleNode> _nodes = [];

    /// <summary>Initializes a new instance of the <see cref="UnlistedChildTree"/> class.</summary>
    internal UnlistedChildTree()
    {
        Add(RootNumber, -1, [Listed]);
        Add(Listed, RootNumber, []);
        Add(Unlisted, RootNumber, []);
    }

    /// <inheritdoc/>
    public int RootId => RootNumber;

    /// <inheritdoc/>
    public int FocusedId => RootNumber;

    /// <inheritdoc/>
    public IObservable<AccessibleChange> Changes { get; } = new SilentChanges();

    /// <inheritdoc/>
    public AccessibleNode? Get(int id) => _nodes.GetValueOrDefault(id);

    /// <inheritdoc/>
    public int HitTest(int x, int y) => RootNumber;

    /// <inheritdoc/>
    public bool DoAction(int id, int action) => false;

    /// <inheritdoc/>
    public bool Focus(int id) => false;

    /// <inheritdoc/>
    public bool SetCaret(int id, int offset) => false;

    /// <summary>Adds a node.</summary>
    /// <param name="id">The node number.</param>
    /// <param name="parentId">The parent's number.</param>
    /// <param name="children">The children's numbers.</param>
    private void Add(int id, int parentId, int[] children) =>
        _nodes[id] = new(id, parentId, AccessibleRole.Group, string.Empty, string.Empty, AccessibleStates.Enabled, new(0, 0, 0, 0), children, 0, 0, 0, string.Empty, [], null, 0);

    /// <summary>A change stream that never produces a change.</summary>
    private sealed class SilentChanges : IObservable<AccessibleChange>
    {
        /// <inheritdoc/>
        public IDisposable Subscribe(IObserver<AccessibleChange> observer) => new Nothing();

        /// <summary>A subscription with nothing to release.</summary>
        private sealed class Nothing : IDisposable
        {
            /// <inheritdoc/>
            public void Dispose()
            {
                // There is no stream to unsubscribe from.
            }
        }
    }
}
