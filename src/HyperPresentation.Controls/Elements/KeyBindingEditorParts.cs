// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The controls of the key binding editor that stay while its list of actions is rebuilt.</summary>
/// <param name="Search">The box that filters actions by words.</param>
/// <param name="Finder">The box that filters actions by the keys pressed.</param>
/// <param name="ClearSearch">The button that clears both boxes.</param>
/// <param name="Undo">The button that takes back the last change.</param>
/// <param name="ResetAll">The button that resets every action.</param>
/// <param name="Status">The sentence that says what just happened.</param>
/// <param name="Count">The sentence that says how many actions are shown.</param>
/// <param name="RecorderPanel">The panel shown while the next chord is recorded.</param>
/// <param name="RecorderPrompt">The sentence that says which action is being recorded.</param>
/// <param name="Recorder">The box that records the chord.</param>
/// <param name="RecorderCancel">The button that stops recording.</param>
/// <param name="ConflictPanel">The panel shown when a chord belongs to another action.</param>
/// <param name="ConflictText">The sentence that explains the conflict.</param>
/// <param name="ConflictUse">The button that takes the chord for the action being changed.</param>
/// <param name="ConflictKeep">The button that leaves the chord where it was.</param>
/// <param name="List">The column that holds a category's expander for each category.</param>
[DebuggerDisplay("KeyBindingEditorParts: {Status}")]
public sealed record KeyBindingEditorParts(
    TextField Search,
    ShortcutField Finder,
    Button ClearSearch,
    Button Undo,
    Button ResetAll,
    RichLabel Status,
    RichLabel Count,
    Column RecorderPanel,
    RichLabel RecorderPrompt,
    ShortcutField Recorder,
    Button RecorderCancel,
    Column ConflictPanel,
    RichLabel ConflictText,
    Button ConflictUse,
    Button ConflictKeep,
    Column List);
