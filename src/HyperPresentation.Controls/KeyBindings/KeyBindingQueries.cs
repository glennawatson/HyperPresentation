// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using HyperPresentation.Controls.Elements;
using HyperPresentation.Core.Input;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>Groups, sorts and filters bindings the same way everywhere: the editor, and any list a host app makes of its own.</summary>
public static class KeyBindingQueries
{
    /// <summary>
    /// Groups the bindings that pass a filter by category. Categories are sorted by name ignoring case, with the bindings that have
    /// no category last, and the bindings of a category are sorted by label.
    /// </summary>
    /// <param name="snapshot">The bindings.</param>
    /// <param name="filter">The filter.</param>
    /// <returns>The groups, which hold at least one binding each.</returns>
    public static ImmutableArray<KeyBindingGroup> Groups(KeyBindingSnapshot snapshot, in KeyBindingFilter filter)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var found = new List<KeyBinding>();
        foreach (var binding in snapshot.Bindings)
        {
            if (filter.Matches(binding))
            {
                found.Add(binding);
            }
        }

        found.Sort(CompareBindings);
        var groups = ImmutableArray.CreateBuilder<KeyBindingGroup>();
        var start = 0;
        while (start < found.Count)
        {
            var end = start;
            var category = found[start].Action.Category;
            while (end < found.Count && string.Equals(found[end].Action.Category, category, StringComparison.OrdinalIgnoreCase))
            {
                end++;
            }

            groups.Add(new(category, [.. found.GetRange(start, end - start)]));
            start = end;
        }

        return groups.ToImmutable();
    }

    /// <summary>Gets whether a chord is a key that also types a character, which a text box would write as well as obey.</summary>
    /// <param name="chord">The chord.</param>
    /// <returns><see langword="true"/> for a letter, digit, space or punctuation key held with no Control, Alt or Meta.</returns>
    public static bool TypesText(KeyChord chord)
    {
        if ((chord.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0 || chord.IsEmpty)
        {
            return false;
        }

        var name = KeyChordText.NameOf(chord.Key);
        return (name.Length == 1 && char.IsAsciiLetter(name[0]))
            || name.StartsWith("Digit", StringComparison.Ordinal)
            || chord.Key is Key.Space or Key.Comma or Key.Period or Key.Plus or Key.Minus;
    }

    /// <summary>Compares two bindings: category first, with the empty category last, then label.</summary>
    /// <param name="left">The first binding.</param>
    /// <param name="right">The second binding.</param>
    /// <returns>A negative number, 0 or a positive number.</returns>
    private static int CompareBindings(KeyBinding left, KeyBinding right)
    {
        var leftEmpty = left.Action.Category.Length == 0;
        if (leftEmpty != (right.Action.Category.Length == 0))
        {
            return leftEmpty ? 1 : -1;
        }

        var byCategory = StringComparer.OrdinalIgnoreCase.Compare(left.Action.Category, right.Action.Category);
        return byCategory != 0 ? byCategory : StringComparer.OrdinalIgnoreCase.Compare(left.Action.Label, right.Action.Label);
    }
}
