// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperCodecs.Imaging;

namespace HyperPresentation.Controls.Elements;

/// <summary>What an <see cref="InkPad"/>'s surface is filled with: the outline of its ink and the ink's colour.</summary>
/// <param name="Path">The outline of every stroke.</param>
/// <param name="Color">The ink colour, as 0xAARRGGBB.</param>
[DebuggerDisplay("InkFill: {Color}")]
public readonly record struct InkFill(ImagePath Path, uint Color);
