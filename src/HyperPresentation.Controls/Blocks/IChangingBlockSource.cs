// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Blocks;

/// <summary>
/// A source of blocks whose number or text changes while a <see cref="Elements.BlockList"/> shows them, such as a document still
/// being read. The list keeps its place and its current block, and loads again the groups a change reaches as they near the screen.
/// </summary>
public interface IChangingBlockSource : IBlockSource
{
    /// <summary>Gets each change. A change may be reported from any thread; the list takes it in on its own.</summary>
    IObservable<BlockChange> Changes { get; }
}
