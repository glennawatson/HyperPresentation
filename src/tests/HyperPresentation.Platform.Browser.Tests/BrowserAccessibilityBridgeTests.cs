// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Platform.Browser.Tests;

/// <summary>Checks that the bridge mirrors a tree as ARIA, keeps the mirror in step with the tree's changes, and carries a screen reader's use of an element back.</summary>
public sealed class BrowserAccessibilityBridgeTests
{
    /// <summary>The number of the window element.</summary>
    private const int Window = 2;

    /// <summary>The number of the button element.</summary>
    private const int Button = 3;

    /// <summary>The number of the label element.</summary>
    private const int Label = 4;

    /// <summary>The number of an element added later.</summary>
    private const int Later = 5;

    /// <summary>The number of an element inside the one added later.</summary>
    private const int Inner = 6;

    /// <summary>A number no element has.</summary>
    private const int Nobody = 99;

    /// <summary>The most elements a fuzzed tree has.</summary>
    private const int MostNodes = 12;

    /// <summary>The most changes a fuzzed tree goes through.</summary>
    private const int MostChanges = 20;

    /// <summary>What separates the calls in an expected log.</summary>
    private const string Then = " | ";

    /// <summary>Verifies that attaching a tree mirrors every element, parents after their children, then the root and the focus.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Attach_MirrorsTheWholeTree()
    {
        var page = new FakeAriaPage();
        using var tree = Form();
        using var bridge = new BrowserAccessibilityBridge(page);
        var before = bridge.IsAssistiveTechnologyActive;
        bridge.Attach(tree);

        await Assert.That(Log(page)).IsEqualTo(
            "set 1 [group] [App] [] [] | set 2 [region] [Main] [] [] | set 3 [button] [Save] [] [Saves the file] | children 3 [] | "
            + "set 4 [] [] [Ready] [] | children 4 [] | children 2 [3,4] | children 1 [2] | root 1 | focus 3");
        await Assert.That(before).IsFalse();
        await Assert.That(bridge.IsAssistiveTechnologyActive).IsTrue();
        await Assert.That(bridge.Tree).IsSameReferenceAs(tree);
        await Assert.That(static () => new BrowserAccessibilityBridge(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => bridge.Attach(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that a changed name, state or value writes the element again, and that a box or a caret that moved writes nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfAnElement_WritesItAgain()
    {
        var page = new FakeAriaPage();
        using var tree = Form();
        using var bridge = new BrowserAccessibilityBridge(page);
        bridge.Attach(tree);
        page.Calls.Clear();
        tree.Put(ScriptedTree.Node(Button, AccessibleRole.Button, "Save all"));
        tree.Tell(AccessibleChangeKind.Name, Button);
        tree.Tell(AccessibleChangeKind.States, Button);
        tree.Tell(AccessibleChangeKind.Bounds, Button);
        tree.Tell(AccessibleChangeKind.Caret, Button);
        tree.Tell(AccessibleChangeKind.Value, Nobody);
        tree.Put(ScriptedTree.Node(Later, AccessibleRole.Button, "Not in the mirror"));
        tree.Tell(AccessibleChangeKind.Name, Later);

        await Assert.That(Log(page)).IsEqualTo("set 3 [button] [Save all] [] [] | set 3 [button] [Save all] [] []");
    }

    /// <summary>Verifies that an added element goes in with everything under it, and that its parent's new children put it in place.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_AddedAndChildren_PutElementsIn()
    {
        var page = new FakeAriaPage();
        using var tree = Form();
        using var bridge = new BrowserAccessibilityBridge(page);
        bridge.Attach(tree);
        page.Calls.Clear();
        tree.Put(ScriptedTree.Node(Later, AccessibleRole.List, "Files", Inner));
        tree.Put(ScriptedTree.Node(Inner, AccessibleRole.ListItem, "One"));
        tree.Put(ScriptedTree.Node(Window, AccessibleRole.Window, "Main", Button, Later));
        tree.Tell(AccessibleChangeKind.Added, Later);
        tree.Tell(AccessibleChangeKind.Children, Window);
        tree.Tell(AccessibleChangeKind.Added, Nobody);

        await Assert.That(Log(page)).IsEqualTo(
            "set 5 [listbox] [Files] [] [] | set 6 [option] [One] [] [] | children 6 [] | children 5 [6] | "
            + "remove 4 | set 2 [region] [Main] [] [] | children 2 [3,5]");
    }

    /// <summary>Verifies that a removed element goes with everything under it, once, and that the focus and spoken words reach the page.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_RemovedFocusAndAnnouncement_ReachThePage()
    {
        var page = new FakeAriaPage();
        using var tree = Form();
        using var bridge = new BrowserAccessibilityBridge(page);
        bridge.Attach(tree);
        page.Calls.Clear();
        tree.Tell(AccessibleChangeKind.Removed, Window);
        tree.Tell(AccessibleChangeKind.Removed, Window);
        tree.FocusedId = -1;
        tree.Tell(AccessibleChangeKind.Focus, Button);
        tree.Announce("Saved");
        tree.Announce(null);

        await Assert.That(Log(page)).IsEqualTo("remove 3 | remove 4 | remove 2 | focus -1 | announce Saved | announce ");
    }

    /// <summary>Verifies that a screen reader using an element focuses it and does its first action, and only focuses one with no action.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Activate_FocusesAndDoesTheFirstAction()
    {
        var page = new FakeAriaPage();
        using var tree = Form();
        var bridge = new BrowserAccessibilityBridge(page);
        page.Activate(Button);
        bridge.Attach(tree);
        page.Activate(Button);
        page.Activate(Label);
        page.Activate(Nobody);
        var asked = string.Join(Then, tree.Asked);
        bridge.Dispose();
        page.Activate(Button);

        await Assert.That(asked).IsEqualTo("focus 3 | action 3 0 | focus 4");
        await Assert.That(string.Join(Then, tree.Asked)).IsEqualTo(asked);
    }

    /// <summary>Verifies that disposing empties the mirror, lets go of the page and stops following the tree, and that a second tree replaces the first.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposeAndAttachAgain_EmptyTheMirror()
    {
        var page = new FakeAriaPage();
        using var first = Form();
        using var second = new ScriptedTree();
        second.Put(ScriptedTree.Node(second.RootId, AccessibleRole.Application, "Other"));
        var bridge = new BrowserAccessibilityBridge(page);
        bridge.Attach(first);
        page.Calls.Clear();
        bridge.Attach(second);
        var replaced = Log(page);
        first.Tell(AccessibleChangeKind.Name, Button);
        page.Calls.Clear();
        bridge.Dispose();
        second.Tell(AccessibleChangeKind.Name, second.RootId);

        await Assert.That(replaced).IsEqualTo("remove 3 | remove 4 | remove 2 | remove 1 | set 1 [group] [Other] [] [] | children 1 [] | root 1 | focus -1");
        await Assert.That(Log(page)).IsEqualTo("remove 1");
        await Assert.That(page.IsDisposed).IsTrue();
        await Assert.That(bridge.Tree).IsNull();
    }

    /// <summary>Verifies that however a tree's elements come and go, the mirror ends with exactly the elements the tree has, each put in once more than it was taken out.</summary>
    [Test]
    [Category("Fuzz")]
    public void AnyChanges_LeaveTheMirrorMatchingTheTree() =>
        Gen.Select(Gen.Int[1, MostNodes], Gen.Int[0, MostNodes].Array[0, MostChanges]).Sample(
            static (count, changes) =>
            {
                var page = new FakeAriaPage();
                using var tree = new ScriptedTree();
                var present = Enumerable.Range(1 + 1, count).ToList();
                tree.Put(ScriptedTree.Node(tree.RootId, AccessibleRole.Application, "App", [.. present]));
                foreach (var id in present)
                {
                    tree.Put(ScriptedTree.Node(id, AccessibleRole.Button, "Item"));
                }

                using var bridge = new BrowserAccessibilityBridge(page);
                bridge.Attach(tree);
                foreach (var change in changes)
                {
                    // Each change takes an element out of the root when it is there and puts it back when it is not.
                    var id = change + 1 + 1;
                    if (!present.Remove(id))
                    {
                        present.Add(id);
                        tree.Put(ScriptedTree.Node(id, AccessibleRole.Button, "Item"));
                    }

                    tree.Put(ScriptedTree.Node(tree.RootId, AccessibleRole.Application, "App", [.. present]));
                    tree.Tell(AccessibleChangeKind.Children, tree.RootId);
                }

                var mirrored = new HashSet<int>();
                foreach (var call in page.Calls)
                {
                    var parts = call.Split(' ');
                    _ = parts[0] switch
                    {
                        "set" => mirrored.Add(int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture)),
                        "remove" => mirrored.Remove(int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture)),
                        _ => false,
                    };
                }

                return mirrored.SetEquals(present.Append(tree.RootId));
            },
            iter: FuzzCounts.CostlyIterations);

    /// <summary>Builds a tree of an app, its window, a button with an action that has the focus, and a label.</summary>
    /// <returns>The tree.</returns>
    private static ScriptedTree Form()
    {
        var tree = new ScriptedTree { FocusedId = Button };
        tree.Put(ScriptedTree.Node(tree.RootId, AccessibleRole.Application, "App", Window));
        tree.Put(ScriptedTree.Node(Window, AccessibleRole.Window, "Main", Button, Label));
        tree.Put(ScriptedTree.Node(Button, AccessibleRole.Button, "Save") with { Actions = [AccessibleActions.Click], Description = "Saves the file" });
        tree.Put(ScriptedTree.Node(Label, AccessibleRole.Label, "Ready"));
        return tree;
    }

    /// <summary>Writes a page's calls as one line.</summary>
    /// <param name="page">The page.</param>
    /// <returns>The calls in order.</returns>
    private static string Log(FakeAriaPage page) => string.Join(Then, page.Calls);
}
