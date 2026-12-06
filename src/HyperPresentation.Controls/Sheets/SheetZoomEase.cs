// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Sheets;

/// <summary>A zoom easing from one value to another over the window's frames, holding a point of the view still.</summary>
/// <param name="IsRunning">Whether it is still easing.</param>
/// <param name="From">The zoom it started from.</param>
/// <param name="To">The zoom it ends at.</param>
/// <param name="Started">When it started, as a timestamp of the host's time provider.</param>
/// <param name="AnchorX">The point across the view, from its left, that stays still.</param>
/// <param name="AnchorY">The point down the view, from its top, that stays still.</param>
[DebuggerDisplay("SheetZoomEase: {From} to {To}, running={IsRunning}")]
public readonly record struct SheetZoomEase(bool IsRunning, double From, double To, long Started, double AnchorX, double AnchorY);
