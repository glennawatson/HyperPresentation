// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Testing;
using HyperPresentation.Windowing.Accessibility;

namespace HyperPresentation.Windowing.Tests;

/// <summary>Checks how navigation behaves at the edges of a tree: unknown elements, elements with no children, and children their parent does not list.</summary>
public sealed class AccessibleNavigationSiblingTests
{
    /// <summary>A number no element has.</summary>
    private const int Nobody = 999;

    /// <summary>Verifies that an element its parent does not list has no siblings.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnUnlistedChild_HasNoSiblings()
    {
        var tree = new UnlistedChildTree();

        await Assert.That(AccessibleNavigation.NextSibling(tree, UnlistedChildTree.Unlisted)).IsEqualTo(AccessibleNavigation.None);
        await Assert.That(AccessibleNavigation.PreviousSibling(tree, UnlistedChildTree.Unlisted)).IsEqualTo(AccessibleNavigation.None);
    }

    /// <summary>Verifies that an element that is not in the tree has no parent, children or siblings.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnUnknownElement_HasNoNeighbours()
    {
        var tree = new FakeAccessibleTree();

        await Assert.That(AccessibleNavigation.Parent(tree, Nobody)).IsEqualTo(AccessibleNavigation.None);
        await Assert.That(AccessibleNavigation.FirstChild(tree, Nobody)).IsEqualTo(AccessibleNavigation.None);
        await Assert.That(AccessibleNavigation.LastChild(tree, Nobody)).IsEqualTo(AccessibleNavigation.None);
        await Assert.That(AccessibleNavigation.NextSibling(tree, Nobody)).IsEqualTo(AccessibleNavigation.None);
    }

    /// <summary>Verifies that an element with no children has no last child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AnElementWithNoChildren_HasNoLastChild() =>
        await Assert.That(AccessibleNavigation.LastChild(new FakeAccessibleTree(), FakeAccessibleTree.FirstLineId)).IsEqualTo(AccessibleNavigation.None);

    /// <summary>Verifies that a missing tree is refused by every call.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AMissingTree_IsRefused()
    {
        await Assert.That(static () => AccessibleNavigation.Parent(null!, 1)).Throws<ArgumentNullException>();
        await Assert.That(static () => AccessibleNavigation.FirstChild(null!, 1)).Throws<ArgumentNullException>();
        await Assert.That(static () => AccessibleNavigation.LastChild(null!, 1)).Throws<ArgumentNullException>();
        await Assert.That(static () => AccessibleNavigation.NextSibling(null!, 1)).Throws<ArgumentNullException>();
    }
}
