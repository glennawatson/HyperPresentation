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
}
