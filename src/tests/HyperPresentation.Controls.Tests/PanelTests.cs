// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Tests;

/// <summary>Checks a panel's children: adding, removing and moving them.</summary>
public sealed class PanelTests
{
    /// <summary>The number of children.</summary>
    private const int Three = 3;

    /// <summary>Verifies that an element can be in one tree only, and that removing finds only a panel's own children.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AddAndRemove_KeepAChildInOnePlace()
    {
        var first = new Column();
        var second = new Column();
        var label = new Label { Text = "x" };
        first.Add(label);

        var removedFromOther = second.Remove(label);
        var removedNull = second.Remove(null!);
        var removed = first.Remove(label);
        second.Add(label);

        await Assert.That(() => first.Add(label)).Throws<InvalidOperationException>();
        await Assert.That(() => first.Add(null!)).Throws<ArgumentNullException>();
        await Assert.That(removedFromOther).IsFalse();
        await Assert.That(removedNull).IsFalse();
        await Assert.That(removed).IsTrue();
        await Assert.That(label.Parent).IsSameReferenceAs(second);
    }

    /// <summary>Verifies that a child moves to a new place, clamped to the ends, and a stranger is left alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MoveChild_KeepsTheOthersInOrder()
    {
        var column = new Column();
        var a = new Label { Text = "a" };
        var b = new Label { Text = "b" };
        var c = new Label { Text = "c" };
        column.Add(a);
        column.Add(b);
        column.Add(c);

        Panels.MoveChild(column, a, int.MaxValue);
        var toEnd = column.Children[^1];
        Panels.MoveChild(column, a, -1);
        var toStart = column.Children[0];
        Panels.MoveChild(column, new Label(), 1);

        await Assert.That(toEnd).IsSameReferenceAs(a);
        await Assert.That(toStart).IsSameReferenceAs(a);
        await Assert.That(column.Children.Count).IsEqualTo(Three);
    }
}
