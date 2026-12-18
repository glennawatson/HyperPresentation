// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>
/// A colour as the three shares, each from 0 to 1, that a <see cref="ColorEditor"/>'s area and bar move, whatever its
/// <see cref="ColorModel"/>: for hue, saturation and value or lightness, the hue as a share of a turn, the saturation and the value
/// or lightness; for red, green and blue, the blue, the red and the green.
/// </summary>
/// <param name="Bar">The share the bar sets when the area is a square: the hue, or the blue.</param>
/// <param name="Across">The share that rises across a square or out from the middle of a wheel: the saturation, or the red.</param>
/// <param name="Up">The share that rises up a square, or that the bar sets for a wheel: the value or lightness, or the green.</param>
[DebuggerDisplay("ColorPlane: {Bar}, {Across}, {Up}")]
public readonly record struct ColorPlane(float Bar, float Across, float Up);
