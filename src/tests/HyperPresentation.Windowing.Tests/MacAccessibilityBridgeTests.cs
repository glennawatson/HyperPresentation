// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.MacOS;
using ReactiveUI.Primitives.Signals;

namespace HyperPresentation.Windowing.Tests;

/// <summary>
/// The parts of the macOS accessibility bridge that need no window: following a tree and letting go of it. Publishing to AppKit is
/// checked on macOS by the window run program. These tests run on every operating system because the bridge touches no native
/// code until a view is attached.
/// </summary>
[SupportedOSPlatform("macos")]
public sealed class MacAccessibilityBridgeTests
{
    /// <summary>A tree must be given.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AttachRejectsNoTree()
    {
        using var bridge = new MacAccessibilityBridge();

        await Assert.That(() => bridge.Attach(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Every kind of change reaches a bridge with no view, and does nothing because there is nothing to publish to.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ChangesWithNoViewDoNothing()
    {
        using var bridge = new MacAccessibilityBridge();
        using var tree = new ScriptedTree();
        bridge.Attach(tree);

        tree.Changes.OnNext(new(AccessibleChangeKind.Announcement, 0, null, null) { Message = "Saved" });
        tree.Changes.OnNext(new(AccessibleChangeKind.Announcement, 0, null, null));
        tree.Changes.OnNext(new(AccessibleChangeKind.Name, FakeAccessibleTree.PageId, null, null));
        tree.Changes.OnCompleted();

        await Assert.That(bridge).IsNotNull();
    }

    /// <summary>A failed change stream leaves the bridge as it was.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task FailedStreamIsIgnored()
    {
        using var bridge = new MacAccessibilityBridge();
        using var tree = new ScriptedTree();
        bridge.Attach(tree);

        tree.Changes.OnError(new InvalidOperationException("The stream failed."));

        await Assert.That(bridge).IsNotNull();
    }

    /// <summary>Attaching a second tree stops following the first, and disposing stops following the second, as often as it is asked.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task AttachReplacesAndDisposeLetsGo()
    {
        var bridge = new MacAccessibilityBridge();
        using var first = new ScriptedTree();
        using var second = new ScriptedTree();

        bridge.Attach(first);
        bridge.Attach(second);

        await Assert.That(first.Changes.HasObservers).IsFalse();
        await Assert.That(second.Changes.HasObservers).IsTrue();

        bridge.Dispose();
        bridge.Dispose();

        await Assert.That(second.Changes.HasObservers).IsFalse();
    }

    /// <summary>Following VoiceOver with no tree does nothing.</summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task FollowVoiceOverWithNoTreeDoesNothing()
    {
        using var bridge = new MacAccessibilityBridge();

        bridge.FollowVoiceOver();
        bridge.FollowVoiceOver(readerOn: true);

        await Assert.That(bridge).IsNotNull();
    }

    /// <summary>
    /// A reader turning on asks the tree for its root once, so the tree builds itself, and asks again only after a new tree is attached.
    /// With no reader on, the tree is left alone.
    /// </summary>
    /// <returns>A task.</returns>
    [Test]
    public async Task ReaderTurningOnBuildsTheTreeOnce()
    {
        using var bridge = new MacAccessibilityBridge();
        using var first = new ScriptedTree();
        using var second = new ScriptedTree();
        bridge.Attach(first);

        bridge.FollowVoiceOver(readerOn: false);
        var whileOff = first.RootLookups;
        bridge.FollowVoiceOver(readerOn: true);
        bridge.FollowVoiceOver(readerOn: true);
        bridge.FollowVoiceOver();
        bridge.Attach(second);
        bridge.FollowVoiceOver(readerOn: true);

        using (Assert.Multiple())
        {
            await Assert.That(whileOff).IsEqualTo(0);
            await Assert.That(first.RootLookups).IsEqualTo(1);
            await Assert.That(second.RootLookups).IsEqualTo(1);
        }
    }

    /// <summary>A tree whose changes the test controls.</summary>
    private sealed class ScriptedTree : IAccessibleTree, IDisposable
    {
        /// <summary>The tree the nodes come from.</summary>
        private readonly FakeAccessibleTree _nodes = new();

        /// <summary>Gets the changes, which the test sends.</summary>
        internal Signal<AccessibleChange> Changes { get; } = new();

        /// <summary>Gets how many times the root was asked for.</summary>
        internal int RootLookups { get; private set; }

        /// <inheritdoc/>
        int IAccessibleTree.RootId => _nodes.RootId;

        /// <inheritdoc/>
        int IAccessibleTree.FocusedId => _nodes.FocusedId;

        /// <inheritdoc/>
        IObservable<AccessibleChange> IAccessibleTree.Changes => Changes;

        /// <inheritdoc/>
        public void Dispose() => Changes.Dispose();

        /// <inheritdoc/>
        public AccessibleNode? Get(int id)
        {
            RootLookups += id == _nodes.RootId ? 1 : 0;
            return _nodes.Get(id);
        }

        /// <inheritdoc/>
        public int HitTest(int x, int y) => _nodes.HitTest(x, y);

        /// <inheritdoc/>
        public bool DoAction(int id, int action) => _nodes.DoAction(id, action);

        /// <inheritdoc/>
        public bool Focus(int id) => _nodes.Focus(id);

        /// <inheritdoc/>
        public bool SetCaret(int id, int offset) => _nodes.SetCaret(id, offset);
    }
}
