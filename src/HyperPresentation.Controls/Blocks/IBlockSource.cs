// Copyright (c) Glenn Watson and Contributors. All rights reserved.
// Glenn Watson and Contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace HyperPresentation.Controls.Blocks;

/// <summary>
/// Where a <see cref="Elements.BlockList"/> gets its blocks: a known number of them, handed over in groups as they come near the
/// screen, so a long document is never read whole. The list asks for a group only once, keeps the most recent few, and cancels a
/// request for a group that has scrolled out of reach before it finishes.
/// </summary>
public interface IBlockSource
{
    /// <summary>Gets the number of blocks in all.</summary>
    int Count { get; }

    /// <summary>Gets how many blocks a group holds, at least one; every group but the last is full.</summary>
    int GroupSize { get; }

    /// <summary>Loads the blocks of a group.</summary>
    /// <param name="group">The group's number, from 0.</param>
    /// <param name="cancellationToken">Cancelled when the group is no longer wanted.</param>
    /// <returns>The group's blocks, as many as <see cref="GroupSize"/>, or fewer for the last group.</returns>
    ValueTask<IReadOnlyList<TextBlock>> LoadAsync(int group, CancellationToken cancellationToken);
}
