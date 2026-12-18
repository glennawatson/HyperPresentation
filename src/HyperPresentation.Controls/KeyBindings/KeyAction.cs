// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Collections.Immutable;
using System.Diagnostics;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.KeyBindings;

/// <summary>One thing a key can do: the controls' own commands and the ones a host app defines.</summary>
/// <param name="Id">The stable name of the action, such as <c>file.save</c>. Files and code refer to the action by it.</param>
/// <param name="Label">The short plain name people read, such as "Save".</param>
/// <param name="Category">The group the action is listed under, such as "Navigation"; empty for none.</param>
/// <param name="Description">One plain sentence saying what the action does; empty for none.</param>
/// <param name="Scope">
/// The place the action's keys work. Two actions in one scope cannot share a chord without a conflict; actions in different scopes
/// can. <see cref="KeyScopes.Controls"/> holds the controls' own commands and <see cref="KeyScopes.App"/> is the host's default.
/// </param>
/// <param name="Defaults">The chords the action has until someone changes them.</param>
[DebuggerDisplay("KeyAction: {Id} ({Category})")]
public sealed record KeyAction(string Id, string Label, string Category, string Description, string Scope, ImmutableArray<KeyChord> Defaults)
{
    /// <summary>Makes an action in the host's own scope with no description.</summary>
    /// <param name="id">The id.</param>
    /// <param name="label">The label.</param>
    /// <param name="category">The category.</param>
    /// <param name="defaults">The default chords.</param>
    /// <returns>The action.</returns>
    public static KeyAction ForApp(string id, string label, string category, params ReadOnlySpan<KeyChord> defaults) =>
        new(id, label, category, string.Empty, KeyScopes.App, [.. defaults]);

    /// <summary>Makes an action in the host's own scope.</summary>
    /// <param name="id">The id.</param>
    /// <param name="label">The label.</param>
    /// <param name="category">The category.</param>
    /// <param name="description">The description.</param>
    /// <param name="defaults">The default chords.</param>
    /// <returns>The action.</returns>
    public static KeyAction ForApp(string id, string label, string category, string description, params ReadOnlySpan<KeyChord> defaults) =>
        new(id, label, category, description, KeyScopes.App, [.. defaults]);
}
