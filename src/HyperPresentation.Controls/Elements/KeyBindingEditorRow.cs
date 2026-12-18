// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The controls of one action in the key binding editor.</summary>
/// <param name="ActionId">The action's id.</param>
/// <param name="Category">The action's category.</param>
/// <param name="Box">The column that holds the row's controls, which is hidden when a search leaves the action out.</param>
/// <param name="Chords">The label that shows the action's keys.</param>
/// <param name="Hint">The label that shows the default, the description and any warning.</param>
/// <param name="Change">The button that records new keys.</param>
/// <param name="Reset">The button that takes the action back to its default keys.</param>
[DebuggerDisplay("KeyBindingEditorRow: {ActionId}")]
public sealed record KeyBindingEditorRow(string ActionId, string Category, Column Box, Label Chords, RichLabel Hint, Button Change, Button Reset);
