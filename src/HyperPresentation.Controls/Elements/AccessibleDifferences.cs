// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Controls.Elements;

/// <summary>Turns the difference between two looks at an element into the changes screen readers are told.</summary>
public static class AccessibleDifferences
{
    /// <summary>Tells the readers each way a node differs from what they were told.</summary>
    /// <param name="before">What they were told.</param>
    /// <param name="after">What is so now.</param>
    /// <param name="changes">Where the changes go.</param>
    /// <returns><see langword="true"/> when anything differed.</returns>
    public static bool Compare(AccessibleNode before, AccessibleNode after, IObserver<AccessibleChange> changes)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        ArgumentNullException.ThrowIfNull(changes);
        var differed = false;
        if (!string.Equals(before.Name, after.Name, StringComparison.Ordinal))
        {
            differed = Tell(changes, AccessibleChangeKind.Name, before, after);
        }

        if (before.States != after.States)
        {
            differed = Tell(changes, AccessibleChangeKind.States, before, after);
        }

        var valued = CompareValue(before, after, changes);
        var typed = CompareText(before, after, changes);
        return differed || valued || typed;
    }

    /// <summary>Tells the readers that the value, or the description that goes with it, changed.</summary>
    /// <param name="before">What they were told.</param>
    /// <param name="after">What is so now.</param>
    /// <param name="changes">Where the changes go.</param>
    /// <returns><see langword="true"/> when anything differed.</returns>
    private static bool CompareValue(AccessibleNode before, AccessibleNode after, IObserver<AccessibleChange> changes)
    {
        // A value that moves on its own, and the description that says it, is told only when the element asks.
        if (after.Value is { Stamp: > 0 and var stamp } && before.Value?.Stamp == stamp)
        {
            return false;
        }

        var differed = false;

        // A description that only says the value in words is told by the value's change.
        if (!string.Equals(before.Hint, after.Hint, StringComparison.Ordinal)
            || (!string.Equals(before.Description, after.Description, StringComparison.Ordinal)
                && !string.Equals(after.Description, after.Value?.Text, StringComparison.Ordinal)))
        {
            differed = Tell(changes, AccessibleChangeKind.Description, before, after);
        }

        if (!Equals(before.Value, after.Value))
        {
            differed = Tell(changes, AccessibleChangeKind.Value, before, after);
        }

        return differed;
    }

    /// <summary>Tells the readers that the text or the caret moved.</summary>
    /// <param name="before">What they were told.</param>
    /// <param name="after">What is so now.</param>
    /// <param name="changes">Where the changes go.</param>
    /// <returns><see langword="true"/> when anything differed.</returns>
    private static bool CompareText(AccessibleNode before, AccessibleNode after, IObserver<AccessibleChange> changes)
    {
        if (before.Text is not { } old || after.Text is not { } now || old == now)
        {
            return false;
        }

        if (!string.Equals(old.Value, now.Value, StringComparison.Ordinal))
        {
            _ = Tell(changes, AccessibleChangeKind.Text, before, after);
        }

        if (old.CaretOffset != now.CaretOffset || old.SelectionStart != now.SelectionStart || old.SelectionEnd != now.SelectionEnd)
        {
            _ = Tell(changes, AccessibleChangeKind.Caret, before, after);
        }

        return true;
    }

    /// <summary>Publishes one change.</summary>
    /// <param name="changes">Where the change goes.</param>
    /// <param name="kind">What changed.</param>
    /// <param name="before">What was told.</param>
    /// <param name="after">What is so now.</param>
    /// <returns><see langword="true"/>.</returns>
    private static bool Tell(IObserver<AccessibleChange> changes, AccessibleChangeKind kind, AccessibleNode before, AccessibleNode after)
    {
        changes.OnNext(new(kind, after.Id, before, after));
        return true;
    }
}
