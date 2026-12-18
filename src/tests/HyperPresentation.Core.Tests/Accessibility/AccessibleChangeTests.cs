// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CsCheck;
using HyperPresentation.Core.Accessibility;
using HyperPresentation.Testing;

namespace HyperPresentation.Core.Tests.Accessibility;

/// <summary>Checks the record of one change to the accessibility tree that a bridge passes to a screen reader.</summary>
public sealed class AccessibleChangeTests
{
    /// <summary>The number of the element in the example changes.</summary>
    private const int NodeId = 7;

    /// <summary>The words an announcement carries.</summary>
    private const string Spoken = "Saved";

    /// <summary>Gets a node to put in the changes.</summary>
    private static AccessibleNode Node => new(
        NodeId,
        -1,
        AccessibleRole.Window,
        "Name",
        string.Empty,
        AccessibleStates.None,
        default,
        [],
        0,
        0,
        0,
        string.Empty,
        [],
        null,
        0);

    /// <summary>Verifies that a change carries what changed, the element's number and the element before and after, with no message.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_KeepsTheKindTheNumberAndBothNodes()
    {
        var before = Node;
        var after = before with { Name = "Other" };

        var change = new AccessibleChange(AccessibleChangeKind.Name, NodeId, before, after);

        using (Assert.Multiple())
        {
            await Assert.That(change.Kind).IsEqualTo(AccessibleChangeKind.Name);
            await Assert.That(change.NodeId).IsEqualTo(NodeId);
            await Assert.That(change.Previous).IsEqualTo(before);
            await Assert.That(change.Current).IsEqualTo(after);
            await Assert.That(change.Message).IsNull();
        }
    }

    /// <summary>Verifies that an added element has no previous node and a removed one has no current node.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task New_AddedAndRemoved_LeaveTheMissingSideNull()
    {
        var added = new AccessibleChange(AccessibleChangeKind.Added, NodeId, null, Node);
        var removed = new AccessibleChange(AccessibleChangeKind.Removed, NodeId, Node, null);

        using (Assert.Multiple())
        {
            await Assert.That(added.Previous).IsNull();
            await Assert.That(added.Current).IsEqualTo(Node);
            await Assert.That(removed.Previous).IsEqualTo(Node);
            await Assert.That(removed.Current).IsNull();
        }
    }

    /// <summary>Verifies that an announcement carries the words a screen reader speaks.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Message_OnAnAnnouncement_HoldsTheSpokenWords()
    {
        var change = new AccessibleChange(AccessibleChangeKind.Announcement, NodeId, null, null) { Message = Spoken };

        await Assert.That(change.Message).IsEqualTo(Spoken);
    }

    /// <summary>Verifies that two changes with the same parts are equal, and that a different message makes them differ.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Equality_SameParts_IsEqual()
    {
        var first = new AccessibleChange(AccessibleChangeKind.Announcement, NodeId, null, null) { Message = Spoken };
        var same = new AccessibleChange(AccessibleChangeKind.Announcement, NodeId, null, null) { Message = Spoken };

        using (Assert.Multiple())
        {
            await Assert.That(first).IsEqualTo(same);
            await Assert.That(first.GetHashCode()).IsEqualTo(same.GetHashCode());
            await Assert.That(first).IsNotEqualTo(same with { Message = "Other" });
        }
    }

    /// <summary>Verifies that any kind, number and message are kept as given.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Category("Fuzz")]
    public async Task New_AnyKindNumberAndMessage_AreKeptAsGiven()
    {
        var checkedCases = 0;
        Gen.Select(Gen.Enum<AccessibleChangeKind>(), FuzzValues.Int, Gen.String.Null()).Sample(
            (kind, id, message) =>
            {
                _ = Interlocked.Increment(ref checkedCases);
                var change = new AccessibleChange(kind, id, null, null) { Message = message };
                return change.Kind == kind && change.NodeId == id && change.Message == message && change.Previous is null && change.Current is null;
            },
            iter: FuzzCounts.Iterations);

        await Assert.That(checkedCases).IsGreaterThanOrEqualTo(FuzzCounts.Iterations);
    }
}
