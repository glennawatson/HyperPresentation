// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Core.Accessibility;

namespace HyperPresentation.Automation;

/// <summary>One way to find elements among those a screen reader is told of: by role, by text, by label or by identifier.</summary>
/// <param name="Kind">What the query looks at.</param>
/// <param name="Role">The role, for a query by role.</param>
/// <param name="Text">The words or the identifier looked for; empty in a query by role takes any name.</param>
/// <param name="Exact">Whether the words must be the whole name with the same capitals, rather than any part of it in any capitals.</param>
[DebuggerDisplay("UiQuery: {Describe()}")]
public readonly record struct UiQuery(UiQueryKind Kind, AccessibleRole Role, string Text, bool Exact)
{
    /// <summary>Makes a query for every element of a role.</summary>
    /// <param name="role">The role.</param>
    /// <returns>The query.</returns>
    public static UiQuery ByRole(AccessibleRole role) => new(UiQueryKind.Role, role, string.Empty, false);

    /// <summary>Makes a query for the elements of a role with a name.</summary>
    /// <param name="role">The role.</param>
    /// <param name="name">The name a screen reader speaks.</param>
    /// <param name="exact">Whether the name must match whole and in the same capitals.</param>
    /// <returns>The query.</returns>
    public static UiQuery ByRole(AccessibleRole role, string name, bool exact)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        return new(UiQueryKind.Role, role, name, exact);
    }

    /// <summary>Makes a query for the elements that show some words themselves, which leaves out a field named by its label and the window.</summary>
    /// <param name="text">The words.</param>
    /// <param name="exact">Whether the words must match whole and in the same capitals.</param>
    /// <returns>The query.</returns>
    public static UiQuery ByText(string text, bool exact)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        return new(UiQueryKind.Text, AccessibleRole.Unknown, text, exact);
    }

    /// <summary>Makes a query for the elements a label names, such as the field after it.</summary>
    /// <param name="text">The label's words.</param>
    /// <param name="exact">Whether the words must match whole and in the same capitals.</param>
    /// <returns>The query.</returns>
    public static UiQuery ByLabel(string text, bool exact)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        return new(UiQueryKind.Label, AccessibleRole.Unknown, text, exact);
    }

    /// <summary>Makes a query for the element with an identifier, which is the element's <c>name</c> in a layout.</summary>
    /// <param name="identifier">The identifier, matched whole and in the same capitals.</param>
    /// <returns>The query.</returns>
    public static UiQuery ById(string identifier)
    {
        ArgumentException.ThrowIfNullOrEmpty(identifier);
        return new(UiQueryKind.Identifier, AccessibleRole.Unknown, identifier, true);
    }

    /// <summary>Determines whether an element is one the query finds.</summary>
    /// <param name="node">The element.</param>
    /// <returns><see langword="true"/> when it is.</returns>
    public bool Matches(AccessibleNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        return Kind switch
        {
            UiQueryKind.Role => node.Role == Role && (Text.Length == 0 || HasWords(node.Name)),
            UiQueryKind.Text => node.Role is not (AccessibleRole.Application or AccessibleRole.Window) && node.LabelledBy < 0 && HasWords(node.Name),
            UiQueryKind.Label => node.LabelledBy >= 0 && HasWords(node.Name),
            UiQueryKind.Identifier => string.Equals(node.Identifier, Text, StringComparison.Ordinal),
            _ => false,
        };
    }

    /// <summary>Says what the query looks for, for a message.</summary>
    /// <returns>The words, such as <c>Button "Save"</c>.</returns>
    public string Describe() => Kind switch
    {
        UiQueryKind.Role when Text.Length == 0 => Role.ToString(),
        UiQueryKind.Role => $"{Role} \"{Text}\"",
        UiQueryKind.Text => $"text \"{Text}\"",
        UiQueryKind.Label => $"label \"{Text}\"",
        UiQueryKind.Identifier => $"id \"{Text}\"",
        _ => "nothing",
    };

    /// <summary>Determines whether a name has the words looked for.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when it has.</returns>
    private bool HasWords(string name) => Exact
        ? string.Equals(name, Text, StringComparison.Ordinal)
        : name.Contains(Text, StringComparison.OrdinalIgnoreCase);
}
