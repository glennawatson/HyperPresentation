// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using System.Numerics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One stroke drawn on an <see cref="InkPad"/>: the points the pointer passed through, in device pixels from the pad's top left corner.</summary>
/// <param name="Points">The points, in the order they were drawn. One point is a tap, drawn as a dot.</param>
[DebuggerDisplay("InkStroke: {Points.Length} points")]
public sealed record InkStroke(Vector2[] Points);
