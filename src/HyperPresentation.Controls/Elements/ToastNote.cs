// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A short notice shown over the bottom of the window for a while, such as "Saved".</summary>
/// <param name="Text">What it says.</param>
/// <param name="Kind">Its kind, which gives its mark's colour.</param>
/// <param name="Shown">When it was shown, as a timestamp of the host's time provider.</param>
/// <param name="Duration">How long it stays.</param>
[DebuggerDisplay("ToastNote: {Text}")]
public sealed record ToastNote(string Text, InfoKind Kind, long Shown, TimeSpan Duration);
