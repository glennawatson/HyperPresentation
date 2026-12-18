// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Icons;

/// <summary>One baked size of an icon: a square of pixels in rows padded for the end point.</summary>
/// <param name="Size">The side of the square in pixels.</param>
/// <param name="RowBytes">The bytes from the start of one row to the start of the next, with the padding.</param>
/// <param name="Offset">Where the first row starts in the baked bytes.</param>
[DebuggerDisplay("BakedLevel: {Size} px")]
public readonly record struct BakedLevel(int Size, int RowBytes, int Offset);
