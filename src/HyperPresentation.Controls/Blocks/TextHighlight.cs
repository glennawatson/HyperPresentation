// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Blocks;

/// <summary>A run of characters shown with a highlight behind them, such as a search match.</summary>
/// <param name="Block">The number of the block in a <see cref="Elements.BlockList"/>; a <see cref="Elements.RichLabel"/> has one block, number 0.</param>
/// <param name="Start">The first character, counted in the block's text without marks.</param>
/// <param name="Length">How many characters; a span with none is ignored, and one that runs past the text is cut at its end.</param>
[DebuggerDisplay("TextHighlight: block {Block} {Start}+{Length}")]
public readonly record struct TextHighlight(int Block, int Start, int Length);
