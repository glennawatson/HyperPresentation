// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;
using HyperPresentation.Platform.Linux.Accessibility.AtSpi;

namespace HyperPresentation.Windowing.Tests.Accessibility;

/// <summary>Turns changes of the tree into the AT-SPI event signals a screen reader hears, over a private bus.</summary>
public sealed class AtSpiChangesTests
{
    /// <summary>The state change signal.</summary>
    private const string StateChanged = "StateChanged";

    /// <summary>The text change signal.</summary>
    private const string TextChanged = "TextChanged";

    /// <summary>The marker signal the tests send last, so they know every earlier signal has arrived.</summary>
    private const string Marker = "Announcement";

    /// <summary>The signal a window sends when it becomes active.</summary>
    private const string Activated = "Activate";

    /// <summary>The signal a window sends when it stops being active.</summary>
    private const string Deactivated = "Deactivate";

    /// <summary>A count of two signals.</summary>
    private const int Pair = 2;

    /// <summary>The number of states that are announced one by one.</summary>
    private const int AnnouncedStates = 10;

    /// <summary>The index of the button among the page's children.</summary>
    private const int ButtonIndex = 1;

    /// <summary>An element number that is in no tree.</summary>
    private const int UnknownId = 77;

    /// <summary>Verifies that an added or removed child is announced to its parent with its place among the siblings.</summary>
    /// <param name="kind">Whether the child was added or removed.</param>
    /// <param name="detail">The detail the signal carries.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AccessibleChangeKind.Added, "add")]
    [Arguments(AccessibleChangeKind.Removed, "remove")]
    public async Task Change_OfAChildIsAnnouncedToItsParent(AccessibleChangeKind kind, string detail)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        var change = kind == AccessibleChangeKind.Added
            ? new AccessibleChange(kind, button.Id, null, button)
            : new AccessibleChange(kind, button.Id, button, null);

        var signals = await ApplyAsync(harness, [change]);

        await Assert.That(signals.Count).IsEqualTo(1);
        await Assert.That(signals[0].Member).IsEqualTo(AtSpiNames.ChildrenChangedSignal);
        await Assert.That(signals[0].Path).IsEqualTo(ScriptedAccessibleTree.PagePath);
        await Assert.That(signals[0].Detail).IsEqualTo(detail);
        await Assert.That(signals[0].First).IsEqualTo(ButtonIndex);
    }

    /// <summary>Verifies that a child whose parent does not list it, or whose parent is not in the tree, is announced at the start.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfAChildWithoutASiblingListIsAnnouncedAtTheStart()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        var stranger = button with { Id = UnknownId, ParentId = UnknownId };
        var unlisted = button with { Id = UnknownId };

        var signals = await ApplyAsync(harness, [new(AccessibleChangeKind.Added, UnknownId, null, stranger), new(AccessibleChangeKind.Added, UnknownId, null, unlisted)]);

        await Assert.That(signals.Count).IsEqualTo(Pair);
        await Assert.That(signals[0].First).IsEqualTo(0);
        await Assert.That(signals[1].First).IsEqualTo(0);
    }

    /// <summary>Verifies that nothing is announced for a child without a parent or without an element, or for a kind of change that has no event.</summary>
    /// <param name="kind">The kind of change.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AccessibleChangeKind.Added)]
    [Arguments(AccessibleChangeKind.Removed)]
    [Arguments(AccessibleChangeKind.Children)]
    [Arguments(AccessibleChangeKind.Bounds)]
    [Arguments(AccessibleChangeKind.Announcement)]
    [Arguments((AccessibleChangeKind)99)]
    public async Task Change_WithNothingToAnnounceSendsNothing(AccessibleChangeKind kind)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var root = harness.Tree.Get(ScriptedAccessibleTree.ApplicationId)!;

        var signals = await ApplyAsync(harness, [new(kind, root.Id, root, root), new(kind, root.Id, null, null)]);

        await Assert.That(signals.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that an emitter cannot be made without a connection or a server.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Emitter_NeedsAConnectionAndASession()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        using (Assert.Multiple())
        {
            await Assert.That(() => new AtSpiEmitter(null!, harness.Session)).Throws<ArgumentNullException>();
            await Assert.That(() => new AtSpiEmitter(harness.Connection, null!)).Throws<ArgumentNullException>();
        }
    }

    /// <summary>Verifies an announcement is sent to screen readers as a signal they speak.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Announcement_IsSpoken()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var change = new AccessibleChange(AccessibleChangeKind.Announcement, ScriptedAccessibleTree.WindowId, null, null) { Message = "Saved" };

        harness.Apply(change);
        var signal = await harness.NextSignalAsync(AtSpiNames.AnnouncementSignal);

        await Assert.That(signal.Text).IsEqualTo("Saved");
        await Assert.That(signal.Path).IsEqualTo(ScriptedAccessibleTree.WindowPath);
    }

    /// <summary>Verifies that a changed name or description is announced as a property change.</summary>
    /// <param name="kind">The kind of change.</param>
    /// <param name="property">The property the signal names.</param>
    /// <param name="expected">The new value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AccessibleChangeKind.Name, "accessible-name", "OK")]
    [Arguments(AccessibleChangeKind.Description, "accessible-description", "")]
    public async Task Change_OfANameOrDescriptionIsAPropertyChange(AccessibleChangeKind kind, string property, string expected)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;

        var signals = await ApplyAsync(harness, [new(kind, button.Id, null, button), new(kind, button.Id, button, null)]);

        await Assert.That(signals.Count).IsEqualTo(Pair);
        await Assert.That(signals[0].Detail).IsEqualTo(property);
        await Assert.That(signals[0].Text).IsEqualTo(expected);
        await Assert.That(signals[1].Text).IsEqualTo(string.Empty);
    }

    /// <summary>Verifies that a changed hint is announced alone, and beside the description only when both changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfAHintIsItsOwnPropertyChange()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        var hinted = button with { Hint = "Saves the file" };
        var both = hinted with { Hint = "Saves a copy", Description = "A copy" };

        var signals = await ApplyAsync(
            harness,
            [new(AccessibleChangeKind.Description, button.Id, button, hinted), new(AccessibleChangeKind.Description, button.Id, hinted, both)]);

        await Assert.That(signals.Select(static signal => signal.Detail)).IsEquivalentTo(["accessible-help-text", "accessible-help-text", "accessible-description"]);
        await Assert.That(signals[0].Text).IsEqualTo("Saves the file");
    }

    /// <summary>Verifies that every announced state that differs is announced, in both directions, and that a window becoming active is announced.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfStatesAnnouncesEachDifference()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;
        const AccessibleStates announced = AccessibleStates.Checked | AccessibleStates.Indeterminate | AccessibleStates.Expanded | AccessibleStates.Selected | AccessibleStates.Pressed
            | AccessibleStates.Busy | AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Invalid;
        var off = button with { States = AccessibleStates.None };
        var on = button with { States = announced | AccessibleStates.Active };

        var turnedOn = await ApplyAsync(harness, [new(AccessibleChangeKind.States, button.Id, off, on)]);
        var turnedOff = await ApplyAsync(harness, [new(AccessibleChangeKind.States, button.Id, on, off)]);

        await Assert.That(turnedOn.Count(static signal => signal.Member == StateChanged && signal.First == 1)).IsEqualTo(AnnouncedStates);
        await Assert.That(turnedOn.Count(static signal => signal.Member == Activated)).IsEqualTo(1);
        await Assert.That(turnedOff.Count(static signal => signal.Member == StateChanged && signal.First == 0)).IsEqualTo(AnnouncedStates);
        await Assert.That(turnedOff.Count(static signal => signal.Member == Deactivated)).IsEqualTo(1);
    }

    /// <summary>Verifies that a state change without both the old and the new element, or without a difference, announces nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfStatesWithNothingDifferentAnnouncesNothing()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;

        var signals = await ApplyAsync(
            harness,
            [
                new(AccessibleChangeKind.States, button.Id, null, button),
                new(AccessibleChangeKind.States, button.Id, button, null),
                new(AccessibleChangeKind.States, button.Id, button, button),
            ]);

        await Assert.That(signals.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that replaced text is announced as a deletion of the old text and an insertion of the new.</summary>
    /// <param name="before">The old text.</param>
    /// <param name="after">The new text.</param>
    /// <param name="expectedCount">How many events are sent.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("old", "new", 2)]
    [Arguments("", "new", 1)]
    [Arguments("old", "", 1)]
    [Arguments("", "", 0)]
    public async Task Change_OfTextIsADeletionAndAnInsertion(string before, string after, int expectedCount)
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var edit = harness.Tree.Get(ScriptedAccessibleTree.EditId)!;

        var signals = await ApplyAsync(
            harness,
            [new(AccessibleChangeKind.Text, edit.Id, edit with { Text = AccessibleText.Plain(before) }, edit with { Text = AccessibleText.Plain(after) })]);

        await Assert.That(signals.Count).IsEqualTo(expectedCount);
        await Assert.That(signals.Count(static signal => signal.Member == TextChanged)).IsEqualTo(expectedCount);
        await Assert.That(signals.Select(static signal => signal.Detail)).IsEquivalentTo(Details(before, after));
    }

    /// <summary>Verifies that a text change of elements without text announces nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfTextWithoutTextAnnouncesNothing()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var button = harness.Tree.Get(ScriptedAccessibleTree.ButtonId)!;

        var signals = await ApplyAsync(harness, [new(AccessibleChangeKind.Text, button.Id, null, null), new(AccessibleChangeKind.Text, button.Id, button, button)]);

        await Assert.That(signals.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a moved caret is announced with its offset, and that a missing element gives offset zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfTheCaretIsAnnouncedWithItsOffset()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());
        var edit = harness.Tree.Get(ScriptedAccessibleTree.EditId)!;

        var withoutText = edit with { Text = null };

        var signals = await ApplyAsync(
            harness,
            [
                new(AccessibleChangeKind.Caret, edit.Id, null, edit),
                new(AccessibleChangeKind.Caret, edit.Id, edit, null),
                new(AccessibleChangeKind.Caret, edit.Id, null, withoutText),
            ]);

        await Assert.That(signals.Select(static signal => signal.Member)).IsEquivalentTo(
            [AtSpiNames.TextCaretMovedSignal, AtSpiNames.TextSelectionChangedSignal, AtSpiNames.TextCaretMovedSignal, AtSpiNames.TextCaretMovedSignal]);
        await Assert.That(signals[0].First).IsEqualTo(ScriptedAccessibleTree.CaretOffset);
        await Assert.That(signals[^1].First).IsEqualTo(0);
    }

    /// <summary>Verifies that a focus change is announced in the old and the new style.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_OfFocusIsAnnouncedTwice()
    {
        await using var harness = await AtSpiHandlerHarness.StartAsync(new());

        var signals = await ApplyAsync(harness, [new(AccessibleChangeKind.Focus, ScriptedAccessibleTree.EditId, null, null)]);

        await Assert.That(signals.Count).IsEqualTo(Pair);
        await Assert.That(signals[0].Member).IsEqualTo(StateChanged);
        await Assert.That(signals[0].Detail).IsEqualTo("focused");
        await Assert.That(signals[1].Member).IsEqualTo(AtSpiNames.FocusSignal);
    }

    /// <summary>Gets the details the text events of a replacement carry.</summary>
    /// <param name="before">The old text.</param>
    /// <param name="after">The new text.</param>
    /// <returns>The details, deletion first.</returns>
    private static string[] Details(string before, string after) =>
        [.. before.Length > 0 ? new[] { "delete" } : [], .. after.Length > 0 ? new[] { "insert" } : []];

    /// <summary>Applies changes and collects the signals they cause.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="changes">The changes.</param>
    /// <returns>The signals, oldest first.</returns>
    private static async Task<List<AtSpiSignal>> ApplyAsync(AtSpiHandlerHarness harness, AccessibleChange[] changes)
    {
        foreach (var change in changes)
        {
            harness.Apply(change);
        }

        harness.Apply(new(AccessibleChangeKind.Announcement, ScriptedAccessibleTree.WindowId, null, null) { Message = "done" });
        return await harness.CollectUntilAsync(Marker);
    }
}
