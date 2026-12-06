// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>A held press on a canvas scroll bar.</summary>
/// <param name="Axis">Which bar was pressed.</param>
/// <param name="ThumbGrab">The distance into the unrounded thumb at the press, or null for a track click.</param>
[DebuggerDisplay("CanvasBarPress {Axis}: {ThumbGrab}")]
internal readonly record struct CanvasBarPress(Orientation Axis, double? ThumbGrab);
