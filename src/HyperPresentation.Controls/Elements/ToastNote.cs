// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A short notice shown over the bottom of the window for a while, such as "Saved", optionally with an action such as "Undo".</summary>
/// <param name="Text">What it says.</param>
/// <param name="Kind">Its kind, which gives its mark's colour.</param>
/// <param name="Shown">When it was shown, or last let go by the pointer or keyboard, as a timestamp of the host's time provider.</param>
/// <param name="Duration">How long it stays.</param>
[DebuggerDisplay("ToastNote: {Text}")]
public sealed record ToastNote(string Text, InfoKind Kind, long Shown, TimeSpan Duration)
{
    /// <summary>Gets the label of the toast's action; empty when it has none.</summary>
    [System.ComponentModel.Localizable(true)]
    public string ActionText { get; init; } = string.Empty;

    /// <summary>Gets the region screen readers see the toast as, or <see langword="null"/> when it has no action.</summary>
    public StatusBar? Region { get; init; }

    /// <summary>Gets the action's button, which is in <see cref="Region"/>, or <see langword="null"/> when the toast has no action.</summary>
    public Button? Action { get; init; }
}
