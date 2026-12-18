// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks the snapshot of one element that a screen reader reads.</summary>
public sealed class AccessibleNodeTests
{
    /// <summary>The number of the element in the example tests.</summary>
    private const int Id = 3;

    /// <summary>The number of the parent in the example tests.</summary>
    private const int ParentId = 2;

    /// <summary>The heading level in the example tests.</summary>
    private const int Level = 2;

    /// <summary>The place in a set in the example tests.</summary>
    private const int Position = 4;

    /// <summary>The size of the set in the example tests.</summary>
    private const int Size = 6;

    /// <summary>The window number in the example tests.</summary>
    private const long Window = 123_456;

    /// <summary>The number of a child in the example tests.</summary>
    private const int Child = 9;

    /// <summary>The left edge of the example bounds.</summary>
    private const int Left = 10;

    /// <summary>The top edge of the example bounds.</summary>
    private const int Top = 20;

    /// <summary>The width of the example bounds.</summary>
    private const int Wide = 30;

    /// <summary>The height of the example bounds.</summary>
    private const int High = 40;

    /// <summary>Verifies that a node keeps every part as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_KeepsEveryPart()
    {
        int[] children = [Child];
        string[] actions = [AccessibleActions.Click, AccessibleActions.Toggle];
        var bounds = new AccessibleBounds(Left, Top, Wide, High);
        var text = AccessibleText.Plain("Body");

        var node = new AccessibleNode(
            Id,
            ParentId,
            AccessibleRole.Window,
            "Title",
            "About the window",
            AccessibleStates.Focused,
            bounds,
            children,
            Level,
            Position,
            Size,
            "main",
            actions,
            text,
            Window);

        using (Assert.Multiple())
        {
            await Assert.That(node.Id).IsEqualTo(Id);
            await Assert.That(node.ParentId).IsEqualTo(ParentId);
            await Assert.That(node.Role).IsEqualTo(AccessibleRole.Window);
            await Assert.That(node.Name).IsEqualTo("Title");
            await Assert.That(node.Description).IsEqualTo("About the window");
            await Assert.That(node.States).IsEqualTo(AccessibleStates.Focused);
            await Assert.That(node.Bounds).IsEqualTo(bounds);
            await Assert.That(node.Children).IsSameReferenceAs(children);
            await Assert.That(node.HeadingLevel).IsEqualTo(Level);
            await Assert.That(node.PositionInSet).IsEqualTo(Position);
            await Assert.That(node.SetSize).IsEqualTo(Size);
            await Assert.That(node.LandmarkType).IsEqualTo("main");
            await Assert.That(node.Actions).IsSameReferenceAs(actions);
            await Assert.That(node.Text).IsEqualTo(text);
            await Assert.That(node.WindowNumber).IsEqualTo(Window);
        }
    }

    /// <summary>Verifies that a change is a new node with the same number, and the old node is left as it was.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task With_ANewName_KeepsTheNumberAndLeavesTheOldNodeAlone()
    {
        var node = Make(Id, "Before");

        var changed = node with { Name = "After" };

        using (Assert.Multiple())
        {
            await Assert.That(changed.Id).IsEqualTo(Id);
            await Assert.That(changed.Name).IsEqualTo("After");
            await Assert.That(node.Name).IsEqualTo("Before");
        }
    }

    /// <summary>Verifies that nodes compare their arrays by reference, so two nodes with equal parts are equal only when they share the arrays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_SharedArrays_IsEqual()
    {
        int[] children = [Child];
        string[] actions = [AccessibleActions.Click];
        var first = Make(Id, "Name") with { Children = children, Actions = actions };
        var same = Make(Id, "Name") with { Children = children, Actions = actions };
        var other = Make(Id, "Name") with { Children = [Child], Actions = actions };

        using (Assert.Multiple())
        {
            await Assert.That(first).IsEqualTo(same);
            await Assert.That(first.GetHashCode()).IsEqualTo(same.GetHashCode());
            await Assert.That(first).IsNotEqualTo(other);
        }
    }

    /// <summary>Verifies that a node keeps any number, name and text as given, for every role and state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task New_AnyPartsAtAll_AreKeptAsGiven()
    {
        var checkedCases = 0;
        Gen.Select(FuzzValues.Int, Gen.Enum<AccessibleRole>(), Gen.String, Gen.Enum<AccessibleStates>(), Gen.Long).Sample(
            (id, role, name, states, window) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var node = new AccessibleNode(id, -1, role, name, string.Empty, states, default, [], 0, 0, 0, string.Empty, [], null, window);
                return node.Id == id && node.Role == role && node.Name == name && node.States == states && node.WindowNumber == window && node == node with { };
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }

    /// <summary>Makes a node with nothing but a number and a name.</summary>
    /// <param name="id">The number.</param>
    /// <param name="name">The name.</param>
    /// <returns>The node.</returns>
    private static AccessibleNode Make(int id, string name) =>
        new(id, -1, AccessibleRole.Application, name, string.Empty, AccessibleStates.None, default, [], 0, 0, 0, string.Empty, [], null, 0);
}
