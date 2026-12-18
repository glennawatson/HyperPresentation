// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.Versioning;
using HyperPresentation.Platform.Windows.Accessibility.Uia;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>
/// Checks how the provider cache finds the root of a window and lets go of elements. The cache is plain managed code, so these run on
/// every system; the class carries the Windows annotation only because the assembly it tests does.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class UiaElementsTests
{
    /// <summary>Verifies that no window has a root when the tree has no application, and that a window the tree no longer holds is skipped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RootOfWindow_NeedsTheApplicationAndTheWindow()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);

        _ = tree.Nodes.Remove(ScriptedUiaTree.WindowId);

        await Assert.That(elements.RootOfWindow(ScriptedUiaTree.OtherWindowNumber)?.Id).IsEqualTo(ScriptedUiaTree.OtherWindowId);
        await Assert.That(elements.RootOfWindow(ScriptedUiaTree.WindowNumber)).IsNull();

        _ = tree.Nodes.Remove(ScriptedUiaTree.ApplicationId);

        await Assert.That(elements.RootOfWindow(ScriptedUiaTree.OtherWindowNumber)).IsNull();
    }

    /// <summary>Verifies that the root of a nested element is found, and that an element cut off from the application has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RootOf_WalksUpToTheWindow()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);

        await Assert.That(elements.RootOf(tree.Nodes[ScriptedUiaTree.WindowId])?.Id).IsEqualTo(ScriptedUiaTree.WindowId);
        await Assert.That(elements.RootOf(tree.Nodes[ScriptedUiaTree.OtherButtonId])?.Id).IsEqualTo(ScriptedUiaTree.OtherWindowId);

        tree.Nodes[ScriptedUiaTree.ButtonId] = tree.Nodes[ScriptedUiaTree.ButtonId] with { ParentId = -1 };

        await Assert.That(elements.RootOf(tree.Nodes[ScriptedUiaTree.ButtonId])).IsNull();

        tree.Nodes[ScriptedUiaTree.ButtonId] = tree.Nodes[ScriptedUiaTree.ButtonId] with { ParentId = ScriptedUiaTree.MissingId };

        await Assert.That(elements.RootOf(tree.Nodes[ScriptedUiaTree.ButtonId])).IsNull();
    }

    /// <summary>Verifies that elements which name each other as parents have no window, rather than being walked for ever.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RootOf_ParentsThatLoopHaveNoWindow()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        tree.Nodes[ScriptedUiaTree.ButtonId] = tree.Nodes[ScriptedUiaTree.ButtonId] with { ParentId = ScriptedUiaTree.CheckBoxId };
        tree.Nodes[ScriptedUiaTree.CheckBoxId] = tree.Nodes[ScriptedUiaTree.CheckBoxId] with { ParentId = ScriptedUiaTree.ButtonId };

        await Assert.That(elements.RootOf(tree.Nodes[ScriptedUiaTree.ButtonId])).IsNull();
    }

    /// <summary>Verifies that a forgotten element is made again the next time it is asked for.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Forget_MakesTheElementAgain()
    {
        using var tree = new ScriptedUiaTree();
        var elements = new UiaElements(tree);
        var first = elements.Get(ScriptedUiaTree.ButtonId);

        elements.Forget(ScriptedUiaTree.ButtonId);

        await Assert.That(elements.Get(ScriptedUiaTree.ButtonId)).IsNotSameReferenceAs(first);
    }
}
