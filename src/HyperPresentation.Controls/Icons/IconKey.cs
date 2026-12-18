// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Icons;

/// <summary>What one cached icon surface shows: the icon, the side of its square and the colour baked into it.</summary>
/// <param name="Image">The icon.</param>
/// <param name="Size">The side of the square in device pixels.</param>
/// <param name="Color">The colour as 0xAARRGGBB, or 0 for an icon that is drawn as it is.</param>
[DebuggerDisplay("IconKey: {Size} px")]
public readonly record struct IconKey(IconImage Image, int Size, uint Color);
