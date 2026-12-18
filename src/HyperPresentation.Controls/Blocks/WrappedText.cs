// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Blocks;

/// <summary>A block of text wrapped to a width: each line's text, and where each starts in the block's text.</summary>
/// <param name="Lines">The text of each line, without the spaces the wrap broke at; there is always at least one line.</param>
/// <param name="Starts">Where each line's text starts in the block's text, so a span of characters can be found on its lines.</param>
[DebuggerDisplay("WrappedText: {Lines.Length} lines")]
public sealed record WrappedText(string[] Lines, int[] Starts);
