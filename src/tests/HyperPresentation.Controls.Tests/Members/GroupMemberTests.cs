// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Controls.Tests.Fuzzing;
using HyperPresentation.Testing;

namespace HyperPresentation.Controls.Tests.Members;

/// <summary>Checks a group keeps the heading it is given, treats a missing one as none, and holds its children in order.</summary>
public sealed class GroupMemberTests
{
    /// <summary>Verifies that a new group has no heading and no children.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_HasNoTitleAndNoChildren()
    {
        using var group = new Group();

        using (Assert.Multiple())
        {
            await Assert.That(group.Title).IsEmpty();
            await Assert.That(group.Children.Count).IsEqualTo(0);
        }
    }

    /// <summary>Verifies that a title reads back, and a missing one becomes empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Title_ReadsBackAndNullBecomesEmpty()
    {
        using var group = new Group { Title = "Network" };
        var set = group.Title;

        group.Title = null!;

        using (Assert.Multiple())
        {
            await Assert.That(set).IsEqualTo("Network");
            await Assert.That(group.Title).IsEmpty();
        }
    }

    /// <summary>Verifies that any text is kept as the title exactly.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyTitle_IsKeptAsGiven()
    {
        var cases = 0;
        FuzzInputs.Text.Sample(
            text =>
            {
                _ = Interlocked.Increment(ref cases);
                using var group = new Group { Title = text! };
                return group.Title == (text ?? string.Empty);
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(cases).IsGreaterThan(0);
    }

    /// <summary>Verifies that whatever is added and removed, the group's children are the ones added and not yet removed, in order.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyAddsAndRemoves_KeepTheChildrenInOrder() =>
        await Assert.That(PanelChildrenChecks.FollowAList(static () => new Group())).IsTrue();

    /// <summary>Verifies that input never changes a group's title or detaches a child.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task AnyInput_KeepsTheTitleAndChildren() =>
        await Assert.That(ElementInWindow.KeepsRule(
            static () => new Group { Title = "Options" },
            static group => group.Title == "Options" && group.Children.All(child => ReferenceEquals(child.Parent, group)))).IsTrue();
}
