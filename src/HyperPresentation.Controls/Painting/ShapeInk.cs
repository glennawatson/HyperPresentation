// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs.Imaging;
using HyperPresentation.Controls.Elements;

namespace HyperPresentation.Controls.Painting;

/// <summary>What a <see cref="Shape"/>'s ellipse or line is drawn from.</summary>
/// <param name="Kind">The kind of shape.</param>
/// <param name="Fill">The inside colour, or one with no alpha for none.</param>
/// <param name="Stroke">The outline colour, or one with no alpha for none.</param>
/// <param name="Width">The outline thickness in device pixels.</param>
/// <param name="Path">The path to fill from, cleared before each use.</param>
/// <param name="Outline">The path the outline of the first is added to, cleared before each use.</param>
[DebuggerDisplay("ShapeInk: {Kind}")]
public readonly record struct ShapeInk(ShapeKind Kind, uint Fill, uint Stroke, float Width, ImagePath Path, ImagePath Outline);
