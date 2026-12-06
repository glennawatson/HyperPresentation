// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Elements;

/// <summary>One tile of a tile view: a picture, such as a page's thumbnail or a file's icon, with its caption under it.</summary>
/// <param name="Caption">The caption, which screen readers speak.</param>
/// <param name="Image">The picture, or <see langword="null"/> for a caption alone.</param>
[DebuggerDisplay("Tile {Caption}")]
public sealed record Tile(string Caption, ImagePixels? Image);
