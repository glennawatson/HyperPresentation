// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;
using HyperPresentation.Text;

namespace HyperPresentation.Controls.Blocks;

/// <summary>How one block's lines are set and where on the screen it starts.</summary>
/// <param name="Style">The style of the block's text.</param>
/// <param name="Step">The distance from one line to the next.</param>
/// <param name="Top">Where the block starts, down the screen.</param>
[DebuggerDisplay("BlockPlace: {Top}, step {Step}")]
public readonly record struct BlockPlace(TextStyle Style, int Step, double Top);
