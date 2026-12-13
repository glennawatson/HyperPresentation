// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A span the user drags over sheets: where the drag started and where it is now, and whether the button is up.</summary>
/// <param name="Start">The point the drag started on.</param>
/// <param name="End">The point the drag is at, which may be on another sheet or on none.</param>
/// <param name="IsFinished">Whether the button was let go, so the span is the one chosen.</param>
[DebuggerDisplay("SheetSpan: {Start} to {End} finished {IsFinished}")]
public readonly record struct SheetSpan(SheetPoint Start, SheetPoint End, bool IsFinished);
