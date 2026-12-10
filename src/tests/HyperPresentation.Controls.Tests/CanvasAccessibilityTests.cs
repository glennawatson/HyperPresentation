// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Accessibility;
using ReactiveUI.Primitives;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks composition, routing, geometry and lifetime of accessible canvas trees.</summary>
public sealed class CanvasAccessibilityTests
{
    /// <summary>The height each canvas takes in the window.</summary>
    private const int PaneHeight = 100;

    /// <summary>A new caret offset in the provider's text.</summary>
    private const int NewCaret = 4;

    /// <summary>Verifies the canvas nodes still sit beside controls, and panes can reuse the same local identifiers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Mount_MapsHitFocusActionsAndCaretToTheRightPane()
    {
        var left = new RecordingAccessibleCanvas();
        var right = new RecordingAccessibleCanvas();
        var first = new Canvas { Height = PaneHeight, AccessibleContent = left };
        var second = new Canvas { Height = PaneHeight, AccessibleContent = right };
        using var column = new Column();
        column.Add(new Button { Text = "Open" });
        column.Add(first);
        column.Add(second);
        using var driver = new ElementDriver(column);
        using var reader = ElementAccessibility.Attach(driver.Host);
        var changed = new List<AccessibleChange>();
        using var watch = reader.Changes.SubscribeSafe(changed.Add);
        var root = reader.Get(reader.RootId);
        ArgumentNullException.ThrowIfNull(root);
        var secondCanvas = reader.Get(root.Children[^1]);
        ArgumentNullException.ThrowIfNull(secondCanvas);

        var firstId = reader.HitTest((int)first.Bounds.X + 1, (int)first.Bounds.Y + 1);
        var secondId = reader.HitTest((int)second.Bounds.X + 1, (int)second.Bounds.Y + 1);
        var chosen = reader.Focus(secondId);
        reader.Sync();
        var action = reader.DoAction(secondId, 1);
        var caret = reader.SetCaret(secondId, NewCaret);
        var node = reader.Get(secondId);
        ArgumentNullException.ThrowIfNull(node);

        await Assert.That(firstId).IsNotEqualTo(secondId);
        await Assert.That(reader.Get(root.Children[0])?.Role).IsEqualTo(AccessibleRole.Button);
        await Assert.That(node.ParentId).IsEqualTo(secondCanvas.Children[0]);
        await Assert.That(node.Bounds.Y).IsEqualTo((int)second.Bounds.Y + RecordingAccessibleCanvas.TextBounds.Y);
        await Assert.That(chosen && action && caret).IsTrue();
        await Assert.That(driver.Host.Focused).IsSameReferenceAs(second);
        await Assert.That(reader.FocusedId).IsEqualTo(secondId);
        await Assert.That(left.Action).IsEqualTo(-1);
        await Assert.That(right.Action).IsEqualTo(1);
        await Assert.That(node.Text?.CaretOffset).IsEqualTo(NewCaret);
        await Assert.That(changed.Single(static change => change.Kind == AccessibleChangeKind.Caret).NodeId).IsEqualTo(secondId);
    }

    /// <summary>Verifies property replacement and removing a branch discard old identifiers and release subscriptions immediately.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Detach_StopsNotificationsAndDoesNotRecycleIdentifiers()
    {
        var old = new RecordingAccessibleCanvas();
        var replacement = new RecordingAccessibleCanvas();
        using var canvas = new Canvas { AccessibleContent = old };
        using var column = new Column();
        column.Add(canvas);
        using var driver = new ElementDriver(column);
        using var reader = ElementAccessibility.Attach(driver.Host);
        var changed = new List<AccessibleChange>();
        using var watch = reader.Changes.SubscribeSafe(changed.Add);
        var oldId = reader.HitTest((int)canvas.Bounds.X + 1, (int)canvas.Bounds.Y + 1);
        canvas.AccessibleContent = replacement;
        var newId = reader.HitTest((int)canvas.Bounds.X + 1, (int)canvas.Bounds.Y + 1);
        var focused = reader.Focus(newId);
        _ = column.Remove(canvas);
        old.Raise(AccessibleChangeKind.Text);
        replacement.Raise(AccessibleChangeKind.Text);

        await Assert.That(oldId).IsNotEqualTo(newId);
        await Assert.That(focused).IsTrue();
        await Assert.That(old.HasSubscriber).IsFalse();
        await Assert.That(replacement.HasSubscriber).IsFalse();
        await Assert.That(reader.Get(oldId)).IsNull();
        await Assert.That(reader.Get(newId)).IsNull();
        await Assert.That(reader.FocusedId).IsEqualTo(-1);
        await Assert.That(reader.DoAction(newId, 0)).IsFalse();
        await Assert.That(changed.Select(static change => change.Kind)).IsEquivalentTo([AccessibleChangeKind.Removed, AccessibleChangeKind.Added, AccessibleChangeKind.Removed]);
    }

    /// <summary>
    /// Verifies that a registry answers nothing for a canvas it has not mounted or a point outside the canvas, keeps a mount set again
    /// with the same tree, refuses a tree the canvas no longer shows, and takes nothing once disposed.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registry_AnswersOnlyForCurrentMounts()
    {
        var tree = new RecordingAccessibleCanvas();
        var stranger = new RecordingAccessibleCanvas();
        var canvas = new Canvas { Height = PaneHeight, AccessibleContent = tree };
        using var column = new Column();
        column.Add(canvas);
        using var driver = new ElementDriver(column);
        using var owner = ElementAccessibility.Attach(driver.Host);
        var registry = new CanvasAccessibility();

        registry.UpdateViewport(canvas);
        var unmounted = (registry.FocusOf(canvas), registry.Hit(canvas, 1, 1), registry.RootOf(canvas));
        registry.Set(canvas, tree, false, owner);
        registry.Set(canvas, tree, true, owner);
        var root = registry.RootOf(canvas);
        var outside = registry.Hit(canvas, -1, -1);
        registry.Set(canvas, stranger, false, owner);
        var refused = registry.RootOf(canvas);
        registry.Dispose();
        registry.Dispose();
        registry.Set(canvas, tree, true, owner);

        await Assert.That(unmounted).IsEqualTo((-1, -1, -1));
        await Assert.That(root).IsGreaterThanOrEqualTo(0);
        await Assert.That(outside).IsEqualTo(-1);
        await Assert.That(refused).IsEqualTo(-1);
        await Assert.That(stranger.HasSubscriber).IsFalse();
        await Assert.That(registry.RootOf(canvas)).IsEqualTo(-1);
    }

    /// <summary>
    /// Verifies that a change for the whole document is reported on its root, one from a mount the window no longer holds is dropped,
    /// and a document that takes itself off its canvas while being read is removed once.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Forward_DropsChangesFromAMountLetGo()
    {
        var tree = new RecordingAccessibleCanvas();
        var canvas = new Canvas { Height = PaneHeight, AccessibleContent = tree };
        using var column = new Column();
        column.Add(canvas);
        using var driver = new ElementDriver(column);
        using var reader = ElementAccessibility.Attach(driver.Host);
        var changed = new List<AccessibleChange>();
        using var watch = reader.Changes.SubscribeSafe(changed.Add);
        using var registry = new CanvasAccessibility();
        var stale = new CanvasAccessibilityMount(registry, reader, canvas, tree);

        tree.Raise(AccessibleChangeKind.Name, -1);
        var whole = changed.Count;
        registry.Forward(stale, new(AccessibleChangeKind.Name, RecordingAccessibleCanvas.TextId, null, null));
        var afterStale = changed.Count;
        tree.WhenRead = () => canvas.AccessibleContent = null;
        canvas.AccessibleContent = new RecordingAccessibleCanvas();

        await Assert.That(whole).IsEqualTo(1);
        await Assert.That(afterStale).IsEqualTo(whole);
        await Assert.That(tree.HasSubscriber).IsFalse();
        await Assert.That(changed.Count(static change => change.Kind == AccessibleChangeKind.Removed)).IsEqualTo(1);
    }

    /// <summary>
    /// Verifies that a document that swaps the canvas's tree while it is being mounted, or as the window subscribes, leaves only the
    /// tree the canvas shows mounted, and no subscription to the one it replaced.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Set_WhenTheDocumentChangesTheTree_KeepsOnlyTheCurrentOne()
    {
        var first = new RecordingAccessibleCanvas();
        var second = new RecordingAccessibleCanvas();
        var canvas = new Canvas { Height = PaneHeight };
        using var column = new Column();
        column.Add(canvas);
        using var driver = new ElementDriver(column);
        using var reader = ElementAccessibility.Attach(driver.Host);

        first.WhenSubscribed = () => canvas.AccessibleContent = null;
        canvas.AccessibleContent = first;
        var droppedOnSubscribe = first.HasSubscriber;
        canvas.AccessibleContent = null;
        second.WhenRootRead = () => canvas.AccessibleContent = first;
        canvas.AccessibleContent = second;

        await Assert.That(droppedOnSubscribe).IsFalse();
        await Assert.That(canvas.AccessibleContent).IsSameReferenceAs(first);
        await Assert.That(first.HasSubscriber).IsTrue();
        await Assert.That(second.HasSubscriber).IsFalse();
    }

    /// <summary>
    /// Verifies that a disabled canvas refuses a reader's actions, caret and focus; that focus fails when the document refuses it or
    /// swaps its tree meanwhile; and that the document's own focus is told only while its canvas has the keyboard.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_GoesThroughOnlyToAUsableCurrentCanvas()
    {
        var tree = new RecordingAccessibleCanvas();
        var canvas = new Canvas { Height = PaneHeight, AccessibleContent = tree };
        using var column = new Column();
        column.Add(canvas);
        using var driver = new ElementDriver(column);
        using var reader = ElementAccessibility.Attach(driver.Host);
        var changed = new List<AccessibleChange>();
        using var watch = reader.Changes.SubscribeSafe(changed.Add);
        var text = reader.HitTest((int)canvas.Bounds.X + 1, (int)canvas.Bounds.Y + 1);
        var root = reader.Get(text)!.ParentId;

        canvas.IsEnabled = false;
        var disabled = (reader.DoAction(text, 0), reader.SetCaret(text, 1), reader.Focus(text));
        canvas.IsEnabled = true;
        var refused = reader.Focus(root);
        tree.WhenFocused = () => canvas.AccessibleContent = new RecordingAccessibleCanvas();
        var swapped = reader.Focus(text);
        var replacement = (RecordingAccessibleCanvas)canvas.AccessibleContent!;
        var unfocused = changed.Count(static change => change.Kind == AccessibleChangeKind.Focus);
        driver.Host.Focus(canvas);
        replacement.Raise(AccessibleChangeKind.Focus);

        await Assert.That(disabled).IsEqualTo((false, false, false));
        await Assert.That(refused).IsFalse();
        await Assert.That(swapped).IsFalse();
        await Assert.That(unfocused).IsEqualTo(0);
        await Assert.That(changed.Count(static change => change.Kind == AccessibleChangeKind.Focus)).IsEqualTo(1);
        await Assert.That(reader.FocusedId).IsNotEqualTo(-1);
    }

    /// <summary>Verifies that a window's tree ignores a canvas outside the window, and changes told to it once disposed, even when disposed twice.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Reader_IgnoresOutsideCanvasesAndChangesAfterDisposal()
    {
        var tree = new RecordingAccessibleCanvas();
        var outside = new Canvas();
        using var column = new Column();
        column.Add(new Label { Text = "x" });
        using var driver = new ElementDriver(column);
        var reader = ElementAccessibility.Attach(driver.Host);
        var changed = new List<AccessibleChange>();
        using var watch = reader.Changes.SubscribeSafe(changed.Add);

        reader.ChangeCanvas(outside, tree);
        var mounted = tree.HasSubscriber;
        reader.Dispose();
        reader.Dispose();
        reader.PublishCanvasChange(outside, new(AccessibleChangeKind.Name, 1, null, null));

        await Assert.That(mounted).IsFalse();
        await Assert.That(changed).IsEmpty();
        await Assert.That(driver.Host.Reader).IsNull();
    }

    /// <summary>Verifies that a node clipped out of a canvas with no width or no height is not shown.</summary>
    /// <param name="width">The canvas width.</param>
    /// <param name="height">The canvas height.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, PaneHeight)]
    [Arguments(PaneHeight, 0)]
    public async Task Get_InAnEmptyViewport_IsNotShowing(int width, int height)
    {
        var tree = new RecordingAccessibleCanvas();
        var canvas = new Canvas { Height = PaneHeight, AccessibleContent = tree };
        using var column = new Column();
        column.Add(canvas);
        using var driver = new ElementDriver(column);
        using var owner = ElementAccessibility.Attach(driver.Host);
        using var registry = new CanvasAccessibility();
        canvas.ElementState.Bounds = new(0, 0, width, height);
        registry.Set(canvas, tree, false, owner);
        _ = registry.TryAddress(registry.RootOf(canvas), out var address);

        var node = registry.Get(address);

        await Assert.That(node).IsNotNull();
        await Assert.That(node!.States & AccessibleStates.Showing).IsEqualTo(AccessibleStates.None);
    }
}
