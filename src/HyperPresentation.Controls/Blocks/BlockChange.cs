// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics;

namespace HyperPresentation.Controls.Blocks;

/// <summary>What changed in the blocks of an <see cref="IChangingBlockSource"/>.</summary>
/// <param name="First">The first block that may differ; every block before it is as it was. Added blocks start at the old number of blocks.</param>
/// <param name="Count">The number of blocks there are now.</param>
[DebuggerDisplay("BlockChange: from {First}, now {Count}")]
public readonly record struct BlockChange(int First, int Count);
