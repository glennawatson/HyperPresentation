// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>The inside and outline colours a <see cref="Shape"/> is drawn in once the look's colours stand in for the unset ones.</summary>
/// <param name="Fill">The inside colour as 0xAARRGGBB.</param>
/// <param name="Stroke">The outline colour as 0xAARRGGBB.</param>
[DebuggerDisplay("ShapeColors: fill {Fill,h}, stroke {Stroke,h}")]
public readonly record struct ShapeColors(uint Fill, uint Stroke);
