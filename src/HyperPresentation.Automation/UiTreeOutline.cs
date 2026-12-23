// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;
using System.Text;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Automation;

/// <summary>Writes the elements a screen reader is told of as an indented outline, to read in a failed test or to compare with one kept.</summary>
public static class UiTreeOutline
{
    /// <summary>The states an outline shows, with the word for each.</summary>
    private static readonly (AccessibleStates State, string Word)[] Shown =
    [
        (AccessibleStates.Focused, "focused"),
        (AccessibleStates.Checked, "checked"),
        (AccessibleStates.Indeterminate, "mixed"),
        (AccessibleStates.Selected, "selected"),
        (AccessibleStates.Expanded, "expanded"),
        (AccessibleStates.Pressed, "pressed"),
        (AccessibleStates.ReadOnly, "read-only"),
        (AccessibleStates.Required, "required"),
        (AccessibleStates.Invalid, "invalid"),
        (AccessibleStates.Busy, "busy"),
        (AccessibleStates.Modal, "modal"),
    ];

    /// <summary>Gets the words an element shows: its text when it can be read by character, else its value in words or as a number, else its name.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The words.</returns>
    public static string TextOf(AccessibleNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Text is { } text
            ? text.Value
            : node.Value switch
            {
                { Text.Length: > 0 } value => value.Text,
                { IsRange: true } value => value.Current.ToString(CultureInfo.InvariantCulture),
                _ => node.Name,
            };
    }

    /// <summary>Says what an element is in a few words, for a message.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The role and the name, such as <c>Button "Save"</c>.</returns>
    public static string Describe(AccessibleNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return node.Name.Length == 0 ? node.Role.ToString() : $"{node.Role} \"{node.Name}\"";
    }

    /// <summary>Writes a tree as an outline: one line for each element, indented under its parent, with its role, name, states, words and identifier.</summary>
    /// <param name="tree">The tree.</param>
    /// <returns>The outline.</returns>
    public static string Write(IAccessibleTree tree)
    {
        ArgumentNullException.ThrowIfNull(tree);
        var text = new StringBuilder();
        var pending = new Stack<(int Id, int Depth)>();
        var visited = new HashSet<int>();
        pending.Push((tree.RootId, 0));
        while (pending.TryPop(out var next))
        {
            // A tree that loops back on itself is written once.
            if (!visited.Add(next.Id) || tree.Get(next.Id) is not { } node)
            {
                continue;
            }

            WriteNode(text.Append(' ', next.Depth << 1).Append("- "), node);
            _ = text.Append('\n');
            for (var i = node.Children.Length - 1; i >= 0; i--)
            {
                pending.Push((node.Children[i], next.Depth + 1));
            }
        }

        return text.ToString();
    }

    /// <summary>Says what an element is and how it is now: its role, name, states, words and identifier, as one line of an outline.</summary>
    /// <param name="node">The element.</param>
    /// <returns>The words, such as <c>CheckBox "Wrap" [checked] #wrap</c>.</returns>
    public static string DescribeState(AccessibleNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        var text = new StringBuilder();
        WriteNode(text, node);
        return text.ToString();
    }

    /// <summary>Writes what one element is and how it is now.</summary>
    /// <param name="text">The text so far.</param>
    /// <param name="node">The element.</param>
    private static void WriteNode(StringBuilder text, AccessibleNode node)
    {
        _ = text.Append(Describe(node));
        if ((node.States & AccessibleStates.Enabled) == 0)
        {
            _ = text.Append(" [disabled]");
        }

        foreach (var (state, word) in Shown)
        {
            if ((node.States & state) != 0)
            {
                _ = text.Append(" [").Append(word).Append(']');
            }
        }

        var words = TextOf(node);
        if (!string.Equals(words, node.Name, StringComparison.Ordinal))
        {
            _ = text.Append(": \"").Append(words).Append('"');
        }

        if (node.Identifier.Length > 0)
        {
            _ = text.Append(" #").Append(node.Identifier);
        }
    }
}
