// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Blocks;

/// <summary>What a reader's view of a block list was built from; when none of it changed, the view is kept.</summary>
/// <param name="First">The first block on the screen.</param>
/// <param name="Last">The last block on the screen.</param>
/// <param name="Current">The current block.</param>
/// <param name="Version">A number that changes when blocks are measured or changed.</param>
/// <param name="Scrolled">How far down the view is, to the pixel.</param>
/// <param name="Width">The width of the view.</param>
/// <param name="Height">The height of the view.</param>
[DebuggerDisplay("BlockListKey: {First}-{Last}, current {Current}")]
public readonly record struct BlockListKey(int First, int Last, int Current, int Version, double Scrolled, double Width, double Height);
