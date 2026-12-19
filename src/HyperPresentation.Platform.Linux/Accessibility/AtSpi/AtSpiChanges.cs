// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Platform.Linux.Accessibility.AtSpi;

/// <summary>Turns a change to the tree into the AT-SPI events a screen reader listens for.</summary>
public static class AtSpiChanges
{
    /// <summary>The app states that are announced as AT-SPI state changes, with their AT-SPI names.</summary>
    private static readonly StateName[] AnnouncedStates =
    [
        new(AccessibleStates.Checked, "checked"),
        new(AccessibleStates.Indeterminate, "indeterminate"),
        new(AccessibleStates.Expanded, "expanded"),
        new(AccessibleStates.Selected, "selected"),
        new(AccessibleStates.Pressed, "pressed"),
        new(AccessibleStates.Busy, "busy"),
        new(AccessibleStates.Enabled, "enabled"),
        new(AccessibleStates.Showing, "showing"),
        new(AccessibleStates.Invalid, "invalid-entry"),
        new(AccessibleStates.Active, "active"),
    ];

    /// <summary>Sends the events for one change.</summary>
    /// <param name="change">The change.</param>
    /// <param name="tree">The tree, to find parents.</param>
    /// <param name="emitter">Where the events are sent.</param>
    public static void Apply(AccessibleChange change, IAccessibleTree tree, AtSpiEmitter emitter)
    {
        switch (change.Kind)
        {
            case AccessibleChangeKind.Added or AccessibleChangeKind.Removed:
            {
                AnnounceChild(change, tree, emitter);
                break;
            }

            case AccessibleChangeKind.Announcement when change.Message is { } message:
            {
                emitter.Announce(change.NodeId, message);
                break;
            }

            case AccessibleChangeKind.Name:
            {
                emitter.PropertyChanged(change.NodeId, "accessible-name", change.Current?.Name ?? string.Empty);
                break;
            }

            case AccessibleChangeKind.Description:
            {
                AnnounceDescription(change, emitter);
                break;
            }

            case AccessibleChangeKind.States:
            {
                AnnounceStates(change, emitter);
                break;
            }

            case AccessibleChangeKind.Text:
            {
                AnnounceText(change, emitter);
                break;
            }

            case AccessibleChangeKind.Caret:
            {
                AnnounceCaret(change, emitter);
                break;
            }

            case AccessibleChangeKind.Value:
            {
                AnnounceValue(change, emitter);
                break;
            }

            case AccessibleChangeKind.Focus:
            {
                emitter.FocusMoved(change.NodeId);
                break;
            }

            default:
            {
                break;
            }
        }
    }

    /// <summary>Announces a child that was added to or removed from its parent.</summary>
    /// <param name="change">The change.</param>
    /// <param name="tree">The tree, to find the parent.</param>
    /// <param name="emitter">Where the event is sent.</param>
    private static void AnnounceChild(AccessibleChange change, IAccessibleTree tree, AtSpiEmitter emitter)
    {
        var added = change.Kind == AccessibleChangeKind.Added;
        var child = added ? change.Current : change.Previous;
        if (child is null || child.ParentId < 0)
        {
            return;
        }

        var siblings = tree.Get(child.ParentId)?.Children;
        emitter.ChildrenChanged(child.ParentId, added, siblings is null ? 0 : Math.Max(IndexOf(siblings, child.Id), 0), child.Id);
    }

    /// <summary>Finds an element among a list of numbers.</summary>
    /// <param name="ids">The numbers.</param>
    /// <param name="id">The number to find.</param>
    /// <returns>The index, or -1.</returns>
    private static int IndexOf(ReadOnlySpan<int> ids, int id)
    {
        for (var index = 0; index < ids.Length; index++)
        {
            if (ids[index] == id)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Announces a new description, a new hint, or both: whichever of the two differs.</summary>
    /// <param name="change">The change.</param>
    /// <param name="emitter">Where the signals go.</param>
    private static void AnnounceDescription(AccessibleChange change, AtSpiEmitter emitter)
    {
        var before = WordsOf(change.Previous);
        var after = WordsOf(change.Current);
        var hinted = !string.Equals(before.Hint, after.Hint, StringComparison.Ordinal);
        if (hinted)
        {
            emitter.PropertyChanged(change.NodeId, "accessible-help-text", after.Hint);
        }

        if (!hinted || !string.Equals(before.Description, after.Description, StringComparison.Ordinal))
        {
            emitter.PropertyChanged(change.NodeId, "accessible-description", after.Description);
        }
    }

    /// <summary>Gets the description and hint of an element, both empty for one that is not there.</summary>
    /// <param name="node">The element, or <see langword="null"/>.</param>
    /// <returns>The words.</returns>
    private static DescribingWords WordsOf(AccessibleNode? node) => node is null ? new(string.Empty, string.Empty) : new(node.Description, node.Hint);

    /// <summary>Announces each state that differs between the old and new element.</summary>
    /// <param name="change">The change.</param>
    /// <param name="emitter">Where the events are sent.</param>
    private static void AnnounceStates(AccessibleChange change, AtSpiEmitter emitter)
    {
        if (change.Previous is not { } before || change.Current is not { } after)
        {
            return;
        }

        foreach (var (flag, name) in AnnouncedStates)
        {
            var was = (before.States & flag) != 0;
            var now = (after.States & flag) != 0;
            if (was != now)
            {
                emitter.StateChanged(after.Id, name, now);
            }
        }

        if (((before.States ^ after.States) & AccessibleStates.Active) != 0)
        {
            emitter.WindowActivity(after.Id, (after.States & AccessibleStates.Active) != 0);
        }
    }

    /// <summary>Announces that all of an element's text was replaced.</summary>
    /// <param name="change">The change.</param>
    /// <param name="emitter">Where the events are sent.</param>
    private static void AnnounceText(AccessibleChange change, AtSpiEmitter emitter)
    {
        var old = change.Previous?.Text?.Value ?? string.Empty;
        var current = change.Current?.Text?.Value ?? string.Empty;
        EmitTextDifference(change.NodeId, old, current, emitter);
    }

    /// <summary>
    /// Tells the bus only the stretch that was taken out and the stretch that was put in, so a reader speaks what was typed
    /// rather than the whole field.
    /// </summary>
    /// <param name="id">The element.</param>
    /// <param name="old">The text before.</param>
    /// <param name="current">The text now.</param>
    /// <param name="emitter">The emitter.</param>
    private static void EmitTextDifference(int id, string old, string current, AtSpiEmitter emitter)
    {
        var start = old.AsSpan().CommonPrefixLength(current);
        var end = 0;
        while (end < old.Length - start && end < current.Length - start && old[^(end + 1)] == current[^(end + 1)])
        {
            end++;
        }

        // Neither end of the stretch may fall between the two halves of one character.
        if (SplitsPair(old, start) || SplitsPair(current, start))
        {
            start--;
        }

        if (SplitsPair(old, old.Length - end) || SplitsPair(current, current.Length - end))
        {
            end--;
        }

        var offset = AtSpiTextOffsets.ToOffset(old, start);
        if (old.Length - end > start)
        {
            emitter.TextChanged(id, false, offset, old[start..^end]);
        }

        if (current.Length - end > start)
        {
            emitter.TextChanged(id, true, offset, current[start..^end]);
        }
    }

    /// <summary>Gets whether an index falls between the two halves of one character.</summary>
    /// <param name="value">The text.</param>
    /// <param name="index">The index.</param>
    /// <returns><see langword="true"/> when it does.</returns>
    private static bool SplitsPair(string value, int index) =>
        index > 0 && index < value.Length && char.IsSurrogatePair(value[index - 1], value[index]);

    /// <summary>Tells the bus where the caret went, and that the selection changed when it did.</summary>
    /// <param name="change">The change.</param>
    /// <param name="emitter">The emitter.</param>
    private static void AnnounceCaret(AccessibleChange change, AtSpiEmitter emitter)
    {
        if (change.Current?.Text is not { } now)
        {
            emitter.CaretMoved(change.NodeId, 0);
            return;
        }

        emitter.CaretMoved(change.NodeId, AtSpiTextOffsets.ToOffset(now.Value, now.CaretOffset));
        var before = change.Previous?.Text;
        var selected = now.SelectionEnd > now.SelectionStart;
        var wasSelected = before is not null && before.SelectionEnd > before.SelectionStart;
        if ((selected || wasSelected) && (before?.SelectionStart != now.SelectionStart || before.SelectionEnd != now.SelectionEnd))
        {
            emitter.TextSelectionChanged(change.NodeId);
        }
    }

    /// <summary>Tells the bus that an element is set to something else.</summary>
    /// <param name="change">The change.</param>
    /// <param name="emitter">The emitter.</param>
    private static void AnnounceValue(AccessibleChange change, AtSpiEmitter emitter)
    {
        if (change.Current?.Value is not { } value)
        {
            return;
        }

        if (value.IsRange)
        {
            emitter.ValueChanged(change.NodeId, value.Current);
            return;
        }

        // Words are read through the Text interface, unless the element has text of its own that tells its changes itself.
        if (change.Current.Text is null)
        {
            EmitTextDifference(change.NodeId, change.Previous?.Value?.Text ?? string.Empty, value.Text, emitter);
        }
    }

    /// <summary>An app state and the name AT-SPI gives it.</summary>
    /// <param name="Flag">The app state.</param>
    /// <param name="Name">The AT-SPI name.</param>
    private readonly record struct StateName(AccessibleStates Flag, string Name);

    /// <summary>What an element is and what it does, in words.</summary>
    /// <param name="Description">What it is.</param>
    /// <param name="Hint">What it does.</param>
    private readonly record struct DescribingWords(string Description, string Hint);
}
